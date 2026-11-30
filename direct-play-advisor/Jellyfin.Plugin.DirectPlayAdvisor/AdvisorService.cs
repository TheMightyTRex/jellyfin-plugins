using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.DirectPlayAdvisor.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Devices;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.DirectPlayAdvisor;

/// <summary>Finds the devices and titles in Jellyfin, runs the checker and keeps the answers.</summary>
public sealed class AdvisorService
{
    private readonly ILibraryManager _library;
    private readonly IMediaSourceManager _sources;
    private readonly IUserManager _users;
    private readonly IDeviceManager _devices;
    private readonly ILogger<AdvisorService> _logger;
    private readonly Checker _checker;
    private int _running;

    public AdvisorService(IApplicationPaths paths, ILibraryManager library, IMediaSourceManager sources, IUserManager users, IDeviceManager devices, MediaBrowser.Controller.MediaEncoding.IMediaEncoder encoder, ILoggerFactory loggerFactory)
    {
        _library = library;
        _sources = sources;
        _users = users;
        _devices = devices;
        _logger = loggerFactory.CreateLogger<AdvisorService>();
        _checker = new Checker(new JellyfinDecider(encoder, loggerFactory));
        Store = new StateStore(Path.Combine(paths.DataPath, "plugins", "DirectPlayAdvisor", "state.json"));
    }

    public StateStore Store { get; }

    public bool Running => Volatile.Read(ref _running) != 0;

    private static PluginConfiguration Config => Plugin.Instance?.Configuration ?? new PluginConfiguration();

    /// <summary>The devices to check: each chosen person's known devices that reported what they play.</summary>
    public IReadOnlyList<DeviceToCheck> Devices(PluginConfiguration config)
    {
        var chosen = new HashSet<string>(config.People ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        var ignored = new HashSet<string>(config.IgnoredDevices ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        var list = new List<DeviceToCheck>();
        foreach (var user in AllUsersRaw())
        {
            if (!config.AllPeople && !chosen.Contains(user.Id.ToString("N")))
            {
                continue;
            }

            var found = _devices.GetDevicesForUser(user.Id);
            foreach (var device in found.Items)
            {
                var name = device.Name ?? device.Id;
                if (ignored.Contains(name))
                {
                    continue;
                }

                var caps = _devices.GetCapabilities(device.Id);
                list.Add(new DeviceToCheck
                {
                    UserId = user.Id.ToString("N"),
                    UserName = user.Username,
                    DeviceId = device.Id,
                    DeviceName = name,
                    Profile = caps?.DeviceProfile
                });
            }
        }

        return list;
    }

    /// <summary>One run: at most the chosen number of titles, never checked or longest ago first.</summary>
    public async Task<RunRecord> RunAsync(string why, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _running, 1) != 0)
        {
            return Store.Load().LastRun ?? new RunRecord { Why = why, Problem = "A check is already running." };
        }

        var started = DateTimeOffset.UtcNow;
        try
        {
            var config = Config;
            var devices = Devices(config);
            var known = Store.Load().Titles;
            var ids = _library.GetItemIds(new InternalItemsQuery
            {
                IncludeItemTypes = new[] { BaseItemKind.Movie, BaseItemKind.Episode },
                IsVirtualItem = false,
                Recursive = true
            });
            var limit = Math.Clamp(config.TitlesPerRun, 100, 5000);
            var picked = Checker.Pick(ids, i => i.ToString("N"), known, limit);
            _logger.LogInformation("Direct play advisor: {Devices} devices, {Found} titles in the library, {Picked} to check", devices.Count, ids.Count, picked.Count);
            var titles = new List<TitleToCheck>();
            foreach (var id in picked)
            {
                var item = _library.GetItemById(id);
                if (item is null || item.IsVirtualItem)
                {
                    continue;
                }

                var source = _sources.GetStaticMediaSources(item, false).FirstOrDefault();
                titles.Add(new TitleToCheck
                {
                    Id = id.ToString("N"),
                    Title = item.Name,
                    Series = (item as MediaBrowser.Controller.Entities.TV.Episode)?.SeriesName ?? string.Empty,
                    Kind = item is MediaBrowser.Controller.Entities.TV.Episode ? "Episode" : "Film",
                    Source = source
                });
            }

            var done = 0;
            var records = _checker.Run(titles, devices, () => DateTimeOffset.UtcNow, r =>
            {
                Store.Update(s => s.Titles[r.Id] = r);
                progress?.Report(100.0 * ++done / Math.Max(1, titles.Count));
            }, cancellationToken);

            var run = Checker.Summarise(records, devices.Count, started, why, (DateTimeOffset.UtcNow - started).TotalSeconds);
            if (config.TagTitles)
            {
                await ApplyTagsAsync(records, run, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await RemoveTagsAsync(run, cancellationToken).ConfigureAwait(false);
            }

            Store.Update(s => s.LastRun = run);
            return run;
        }
        finally
        {
            Volatile.Write(ref _running, 0);
        }
    }

    private async Task ApplyTagsAsync(IReadOnlyList<TitleRecord> records, RunRecord run, CancellationToken cancellationToken)
    {
        foreach (var r in records)
        {
            if (_library.GetItemById(Guid.Parse(r.Id)) is not { } item)
            {
                continue;
            }

            var tags = item.Tags ?? Array.Empty<string>();
            var has = tags.Contains(Checker.Tag, StringComparer.OrdinalIgnoreCase);
            var want = Checker.Converts(r);
            if (want == has)
            {
                continue;
            }

            item.Tags = want ? tags.Append(Checker.Tag).ToArray() : tags.Where(t => !string.Equals(t, Checker.Tag, StringComparison.OrdinalIgnoreCase)).ToArray();
            await item.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
            if (want)
            {
                run.Tagged++;
            }
            else
            {
                run.Untagged++;
            }
        }
    }

    /// <summary>When tagging is inactive, takes our tag off the titles that still carry it, so turning it off leaves nothing behind.</summary>
    private async Task RemoveTagsAsync(RunRecord run, CancellationToken cancellationToken)
    {
        var tagged = _library.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = new[] { BaseItemKind.Movie, BaseItemKind.Episode },
            Tags = new[] { Checker.Tag },
            Recursive = true
        });
        foreach (var item in tagged)
        {
            item.Tags = (item.Tags ?? Array.Empty<string>()).Where(t => !string.Equals(t, Checker.Tag, StringComparison.OrdinalIgnoreCase)).ToArray();
            await item.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
            run.Untagged++;
        }
    }

#if JELLYFIN_12
    private IEnumerable<Jellyfin.Database.Implementations.Entities.User> AllUsersRaw() => _users.GetUsers();
#else
    private IEnumerable<Jellyfin.Database.Implementations.Entities.User> AllUsersRaw() => _users.Users;
#endif

    /// <summary>The people in Jellyfin, for the settings page.</summary>
    public IEnumerable<(string Id, string Name)> AllUsers() => AllUsersRaw().Select(u => (u.Id.ToString("N"), u.Username));
}

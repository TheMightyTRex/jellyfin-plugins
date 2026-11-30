using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.PlaybackEndingActions.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Session;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.PlaybackEndingActions;

/// <summary>Finds the finished series in Jellyfin, and keeps or moves them when asked.</summary>
public sealed class EndingService
{
    private readonly ILibraryManager _library;
    private readonly IUserManager _users;
    private readonly IUserDataManager _data;
    private readonly ISessionManager _sessions;
    private readonly ILogger<EndingService> _logger;
    private int _running;

    public EndingService(IApplicationPaths paths, ILibraryManager library, IUserManager users, IUserDataManager data, ISessionManager sessions, ILoggerFactory loggerFactory)
    {
        _library = library;
        _users = users;
        _data = data;
        _sessions = sessions;
        _logger = loggerFactory.CreateLogger<EndingService>();
        Store = new StateStore(Path.Combine(paths.DataPath, "plugins", "PlaybackEndingActions", "state.json"));
    }

    public StateStore Store { get; }

    public bool Running => Volatile.Read(ref _running) != 0;

    private static PluginConfiguration Config => Plugin.Instance?.Configuration ?? new PluginConfiguration();

#if JELLYFIN_12
    private IEnumerable<Jellyfin.Database.Implementations.Entities.User> AllUsersRaw() => _users.GetUsers();
#else
    private IEnumerable<Jellyfin.Database.Implementations.Entities.User> AllUsersRaw() => _users.Users;
#endif

    /// <summary>The people in Jellyfin, for the settings page.</summary>
    public IEnumerable<(string Id, string Name)> AllUsers() => AllUsersRaw().Select(u => (u.Id.ToString("N"), u.Username));

    private List<string> LibraryRoots() => _library.GetVirtualFolders().SelectMany(f => f.Locations ?? Array.Empty<string>()).ToList();

    /// <summary>Checks every series for the chosen people and updates the list. Reads only.</summary>
    public Task<RunRecord> RunAsync(IProgress<double>? progress, CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _running, 1) != 0)
        {
            return Task.FromResult(Store.Load().LastRun ?? new RunRecord { Problem = "A check is already running." });
        }

        try
        {
            var config = Config;
            var chosen = AllUsersRaw().Where(u => (config.People ?? Array.Empty<string>()).Contains(u.Id.ToString("N"), StringComparer.OrdinalIgnoreCase)).ToList();
            var finished = new List<SeriesRecord>();
            var checkedCount = 0;
            if (chosen.Count > 0)
            {
                var ids = _library.GetItemIds(new InternalItemsQuery { IncludeItemTypes = new[] { BaseItemKind.Series }, Recursive = true });
                var people = chosen.Select(u => u.Id.ToString("N")).ToList();
                for (var i = 0; i < ids.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    checkedCount++;
                    progress?.Report(100.0 * i / Math.Max(1, ids.Count));
                    if (_library.GetItemById(ids[i]) is not Series series)
                    {
                        continue;
                    }

                    var episodes = _library.GetItemList(new InternalItemsQuery { IncludeItemTypes = new[] { BaseItemKind.Episode }, AncestorIds = new[] { series.Id }, IsVirtualItem = false, Recursive = true });
                    var facts = new List<EpisodeFacts>();
                    foreach (var e in episodes)
                    {
                        var f = new EpisodeFacts { Season = (e as Episode)?.ParentIndexNumber ?? 1, Path = e.Path ?? string.Empty };
                        foreach (var u in chosen)
                        {
                            if (_data.GetUserData(u, e)?.Played == true)
                            {
                                f.PlayedBy.Add(u.Id.ToString("N"));
                            }
                        }

                        facts.Add(f);
                    }

                    if (FinishRules.IsFinished(facts, people, config.FewestEpisodes))
                    {
                        finished.Add(new SeriesRecord { Id = series.Id.ToString("N"), Name = series.Name, Path = series.Path ?? string.Empty, Episodes = facts.Count(f => f.Season != 0) });
                    }
                }
            }

            var run = new RunRecord { At = DateTimeOffset.UtcNow, SeriesChecked = checkedCount, Finished = finished.Count };
            Store.Update(s =>
            {
                StateStore.Merge(s, finished, run.At);
                s.LastRun = run;
            });
            _logger.LogInformation("Playback ending actions: {Checked} series checked, {Finished} finished", checkedCount, finished.Count);
            return Task.FromResult(run);
        }
        finally
        {
            Volatile.Write(ref _running, 0);
        }
    }

    /// <summary>Keeps a series: it is not offered again unless new episodes arrive.</summary>
    public string Keep(string id)
    {
        string name = string.Empty;
        Store.Update(s =>
        {
            if (s.Series.TryGetValue(id, out var r))
            {
                r.Status = "Kept";
                r.Message = "Kept. Nothing was changed.";
                r.At = DateTimeOffset.UtcNow;
                name = r.Name;
            }
        });
        return name.Length == 0 ? "That series is not on the list." : name + " is kept. Nothing was changed.";
    }

    /// <summary>Moves a series to the holding folder, or in practice mode says what it would do.</summary>
    public string Move(string id)
    {
        var config = Config;
        var record = Store.Load().Series.GetValueOrDefault(id);
        if (record is null)
        {
            return "That series is not on the list.";
        }

        if (Guid.TryParse(id, out var guid) && _sessions.Sessions.Any(x => x.NowPlayingItem?.SeriesId == guid))
        {
            return "Someone is watching " + record.Name + " now, so it was not moved. Try again when they have finished.";
        }

        var result = Mover.Move(record.Path, LibraryRoots(), config.HoldingFolder, config.PracticeMode);
        Store.Update(s =>
        {
            if (!s.Series.TryGetValue(id, out var r))
            {
                return;
            }

            r.Message = result.Message;
            r.At = DateTimeOffset.UtcNow;
            r.Status = result.Outcome switch
            {
                MoveOutcome.Moved => "Moved",
                MoveOutcome.WouldMove => "WouldMove",
                _ => "Failed"
            };
            if (result.Outcome == MoveOutcome.Moved)
            {
                r.HeldAt = result.To;
            }
        });
        if (result.Outcome == MoveOutcome.Moved)
        {
            _library.QueueLibraryScan();
        }

        return result.Message;
    }

    /// <summary>Puts a moved series back where it was.</summary>
    public string PutBack(string id)
    {
        var record = Store.Load().Series.GetValueOrDefault(id);
        if (record is null || record.Status != "Moved")
        {
            return "That series is not in the holding folder.";
        }

        var result = Mover.PutBack(record.Path, record.HeldAt);
        Store.Update(s =>
        {
            if (s.Series.TryGetValue(id, out var r))
            {
                r.Message = result.Message;
                if (result.Outcome == MoveOutcome.Moved)
                {
                    r.Status = "Offered";
                    r.HeldAt = string.Empty;
                }
            }
        });
        if (result.Outcome == MoveOutcome.Moved)
        {
            _library.QueueLibraryScan();
        }

        return result.Message;
    }
}

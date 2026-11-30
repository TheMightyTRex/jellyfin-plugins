using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Jellyfin.Plugin.DirectPlayAdvisor;

/// <summary>
/// Checks titles against devices and records what would be converted. Pure logic: Jellyfin is asked through
/// <see cref="IPlayDecider"/>, so the tests need no server. Never touches a file.
/// </summary>
public sealed class Checker
{
    /// <summary>The tag a title gets when it would be converted on some device, if tagging is active.</summary>
    public const string Tag = "Transcodes on some devices";

    private readonly IPlayDecider _decider;

    public Checker(IPlayDecider decider)
    {
        _decider = decider;
    }

    /// <summary>
    /// The titles to check in one run: those never checked first, then the longest unchecked, at most <paramref name="limit"/>.
    /// </summary>
    public static IReadOnlyList<T> Pick<T>(IEnumerable<T> all, Func<T, string> id, IReadOnlyDictionary<string, TitleRecord> known, int limit)
    {
        return all
            .OrderBy(t => known.TryGetValue(id(t), out var r) ? r.CheckedAt : DateTimeOffset.MinValue)
            .Take(Math.Max(0, limit))
            .ToList();
    }

    /// <summary>Checks one title on every device and returns what it found.</summary>
    public TitleRecord Check(TitleToCheck title, IReadOnlyList<DeviceToCheck> devices, DateTimeOffset now)
    {
        var record = new TitleRecord { Id = title.Id, Title = title.Title, Series = title.Series, Kind = title.Kind, CheckedAt = now, DevicesChecked = devices.Count };
        foreach (var device in devices)
        {
            var verdict = device.Profile is null ? new Verdict(PlayMethod.Unknown, string.Empty) : _decider.Decide(title, device);
            if (verdict.Method is PlayMethod.DirectPlay)
            {
                continue;
            }

            record.Findings.Add(new Finding
            {
                UserName = device.UserName,
                DeviceName = device.DeviceName,
                Method = verdict.Method.ToString(),
                Reasons = Reasons.Words(verdict.ReasonNames).ToList()
            });
        }

        return record;
    }

    /// <summary>Whether a title would be converted on at least one device: the only case that is tagged.</summary>
    public static bool Converts(TitleRecord record) => record.Findings.Any(f => f.Method == nameof(PlayMethod.Transcode));

    /// <summary>Counts for the run record.</summary>
    public static RunRecord Summarise(IReadOnlyCollection<TitleRecord> records, int devices, DateTimeOffset at, string why, double seconds)
    {
        var all = records.SelectMany(r => r.Findings).ToList();
        return new RunRecord
        {
            At = at,
            Why = why,
            Titles = records.Count,
            Devices = devices,
            Transcode = records.Count(Converts),
            DirectStream = records.Count(r => r.Findings.Any(f => f.Method == nameof(PlayMethod.DirectStream)) && !Converts(r)),
            Unknown = all.Count(f => f.Method == nameof(PlayMethod.Unknown)),
            Seconds = seconds
        };
    }

    /// <summary>Runs over the titles one at a time, saving and reporting after each, until done or cancelled.</summary>
    public IReadOnlyList<TitleRecord> Run(IReadOnlyList<TitleToCheck> titles, IReadOnlyList<DeviceToCheck> devices, Func<DateTimeOffset> clock, Action<TitleRecord>? each, CancellationToken cancellationToken)
    {
        var done = new List<TitleRecord>();
        foreach (var title in titles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var record = Check(title, devices, clock());
            done.Add(record);
            each?.Invoke(record);
        }

        return done;
    }
}

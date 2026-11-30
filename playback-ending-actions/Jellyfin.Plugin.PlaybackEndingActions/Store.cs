using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Jellyfin.Plugin.PlaybackEndingActions;

/// <summary>A series the plug-in has found finished, and what was decided.</summary>
public sealed class SeriesRecord
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public int Episodes { get; set; }

    /// <summary>Gets or sets Offered, Kept, WouldMove, Moved or Failed.</summary>
    public string Status { get; set; } = "Offered";

    public string Message { get; set; } = string.Empty;

    public string HeldAt { get; set; } = string.Empty;

    public DateTimeOffset At { get; set; }
}

/// <summary>What the last check did.</summary>
public sealed class RunRecord
{
    public DateTimeOffset At { get; set; }

    public int SeriesChecked { get; set; }

    public int Finished { get; set; }

    public string Problem { get; set; } = string.Empty;
}

/// <summary>Everything the plug-in remembers, in one small file in its data folder.</summary>
public sealed class State
{
    public RunRecord? LastRun { get; set; }

    public Dictionary<string, SeriesRecord> Series { get; set; } = new(StringComparer.Ordinal);
}

/// <summary>Reads and writes the state file, one change at a time, replacing it in one step.</summary>
public sealed class StateStore
{
    private static readonly JsonSerializerOptions _json = new() { WriteIndented = false };
    private readonly string _path;
    private readonly object _lock = new();

    public StateStore(string path)
    {
        _path = path;
    }

    public State Load()
    {
        lock (_lock)
        {
            try
            {
                return File.Exists(_path) ? JsonSerializer.Deserialize<State>(File.ReadAllText(_path), _json) ?? new State() : new State();
            }
            catch (Exception e) when (e is IOException or JsonException)
            {
                return new State();
            }
        }
    }

    public State Update(Action<State> change)
    {
        lock (_lock)
        {
            var s = Load();
            change(s);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_path)!);
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(s, _json));
            File.Move(tmp, _path, true);
            return s;
        }
    }

    /// <summary>
    /// Brings the list up to date with the series now finished: new ones are offered, a kept one is offered again when it
    /// has more episodes than when it was kept, and an offered one that is no longer finished is dropped.
    /// </summary>
    public static void Merge(State state, IReadOnlyList<SeriesRecord> finished, DateTimeOffset now)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var f in finished)
        {
            ids.Add(f.Id);
            if (!state.Series.TryGetValue(f.Id, out var old))
            {
                f.At = now;
                state.Series[f.Id] = f;
                continue;
            }

            old.Name = f.Name;
            if (old.Status is "Offered" or "Failed" or "WouldMove" or "Kept")
            {
                if (old.Status == "Kept" && f.Episodes > old.Episodes)
                {
                    old.Status = "Offered";
                    old.Message = "New episodes arrived after you chose to keep it.";
                }

                if (old.Status != "Kept")
                {
                    old.Path = f.Path;
                    old.Episodes = f.Episodes;
                }
            }
        }

        foreach (var gone in state.Series.Where(kv => kv.Value.Status is "Offered" or "Failed" or "WouldMove" && !ids.Contains(kv.Key)).Select(kv => kv.Key).ToList())
        {
            state.Series.Remove(gone);
        }
    }
}

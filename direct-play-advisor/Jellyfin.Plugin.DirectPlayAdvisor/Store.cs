using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Jellyfin.Plugin.DirectPlayAdvisor;

/// <summary>Everything the plug-in remembers, in one small file in its data folder.</summary>
public sealed class State
{
    public RunRecord? LastRun { get; set; }

    public Dictionary<string, TitleRecord> Titles { get; set; } = new(StringComparer.Ordinal);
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
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(s, _json));
            File.Move(tmp, _path, true);
            return s;
        }
    }
}

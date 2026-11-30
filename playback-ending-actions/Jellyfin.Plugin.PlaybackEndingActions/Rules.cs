using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Jellyfin.Plugin.PlaybackEndingActions;

/// <summary>An episode and who has watched it.</summary>
public sealed class EpisodeFacts
{
    public int Season { get; set; }

    public string Path { get; set; } = string.Empty;

    public HashSet<string> PlayedBy { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>When a series counts as finished.</summary>
public static class FinishRules
{
    /// <summary>
    /// A series is finished when every chosen person has watched every episode. Specials (season 0) do not count.
    /// Nobody chosen means nothing is ever finished, so the plug-in does nothing until someone is chosen.
    /// </summary>
    public static bool IsFinished(IReadOnlyList<EpisodeFacts> episodes, IReadOnlyList<string> people, int fewest)
    {
        var counted = episodes.Where(e => e.Season != 0).ToList();
        if (people.Count == 0 || counted.Count < Math.Max(1, fewest))
        {
            return false;
        }

        return people.All(p => counted.All(e => e.PlayedBy.Contains(p)));
    }
}

/// <summary>What happened to a move.</summary>
public enum MoveOutcome
{
    Moved,
    WouldMove,
    Refused,
    Failed
}

/// <summary>The answer to a move, in words for the page.</summary>
public sealed record MoveResult(MoveOutcome Outcome, string Message, string From, string To, int Files, long Bytes);

/// <summary>
/// Moves a series folder into the holding folder, or back. It only ever renames a folder on the same disk: it never
/// copies, never deletes, and refuses anything unusual.
/// </summary>
public static class Mover
{
    private static string Full(string p) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(p));

    private static bool Inside(string child, string parent)
        => Full(child).StartsWith(Full(parent) + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    private static bool Same(string a, string b) => string.Equals(Full(a), Full(b), StringComparison.Ordinal);

    /// <summary>Returns why a series folder may not be moved, or null when it may.</summary>
    public static string? Refusal(string source, IReadOnlyCollection<string> libraryRoots, string holding)
    {
        if (string.IsNullOrWhiteSpace(holding) || !Path.IsPathRooted(holding))
        {
            return "Choose a holding folder first, with its full path.";
        }

        if (string.IsNullOrWhiteSpace(source) || !Directory.Exists(source))
        {
            return "The series folder is not there any more.";
        }

        if (libraryRoots.Any(r => Same(r, holding) || Inside(holding, r) || Inside(r, holding)))
        {
            return "The holding folder must be outside every library, and no library may be inside it.";
        }

        if (libraryRoots.Any(r => Same(r, source)))
        {
            return "This folder is a whole library, so it is never moved.";
        }

        if (!libraryRoots.Any(r => Inside(source, r)))
        {
            return "This folder is not inside a library, so it is left alone.";
        }

        if (Same(source, holding) || Inside(source, holding))
        {
            return "This folder is already in the holding folder.";
        }

        return null;
    }

    private static (int Files, long Bytes) Size(string folder)
    {
        var files = 0;
        long bytes = 0;
        foreach (var f in new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories))
        {
            files++;
            bytes += f.Length;
        }

        return (files, bytes);
    }

    /// <summary>Where a folder would go in the holding folder: its own name, or the name and a number when that is taken.</summary>
    public static string Destination(string source, string holding)
    {
        var name = Path.GetFileName(Full(source));
        var target = Path.Combine(holding, name);
        for (var n = 2; Directory.Exists(target) || File.Exists(target); n++)
        {
            target = Path.Combine(holding, name + " (" + n + ")");
        }

        return target;
    }

    /// <summary>Moves the folder, or in practice mode only says what it would do. Nothing is deleted either way.</summary>
    public static MoveResult Move(string source, IReadOnlyCollection<string> libraryRoots, string holding, bool practice)
    {
        var why = Refusal(source, libraryRoots, holding);
        if (why is not null)
        {
            return new MoveResult(MoveOutcome.Refused, why, source, string.Empty, 0, 0);
        }

        var to = Destination(source, holding);
        var (files, bytes) = Size(source);
        if (practice)
        {
            return new MoveResult(MoveOutcome.WouldMove, "Practice mode: nothing was moved. It would move " + files + " files to " + to + ".", source, to, files, bytes);
        }

        try
        {
            Directory.CreateDirectory(holding);
            Directory.Move(source, to);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new MoveResult(MoveOutcome.Failed, "It was not moved, and nothing was changed. Jellyfin could not move the folder: " + e.Message + " The holding folder must be on the same disk as the library, and Jellyfin must be allowed to write to both.", source, to, files, bytes);
        }

        return new MoveResult(MoveOutcome.Moved, "Moved " + files + " files to " + to + ". Nothing was deleted.", source, to, files, bytes);
    }

    /// <summary>Puts a moved folder back where it came from, unless something is there now.</summary>
    public static MoveResult PutBack(string original, string held)
    {
        if (string.IsNullOrWhiteSpace(held) || !Directory.Exists(held))
        {
            return new MoveResult(MoveOutcome.Refused, "The folder is not in the holding folder any more, so it cannot be put back.", original, held, 0, 0);
        }

        if (Directory.Exists(original) || File.Exists(original))
        {
            return new MoveResult(MoveOutcome.Refused, "Something is already at " + original + ", so nothing was put back.", original, held, 0, 0);
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Full(original))!);
            Directory.Move(held, original);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new MoveResult(MoveOutcome.Failed, "It was not put back, and nothing was changed: " + e.Message, original, held, 0, 0);
        }

        return new MoveResult(MoveOutcome.Moved, "Put back at " + original + ".", held, original, 0, 0);
    }
}

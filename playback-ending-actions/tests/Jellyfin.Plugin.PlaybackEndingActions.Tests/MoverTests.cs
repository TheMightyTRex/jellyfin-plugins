using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Jellyfin.Plugin.PlaybackEndingActions.Tests;

/// <summary>Real folders in a temporary place: the move must never delete, and must refuse anything unusual.</summary>
public sealed class MoverTests : IDisposable
{
    private readonly string _top = Path.Combine(Path.GetTempPath(), "pea-" + Guid.NewGuid().ToString("N"));
    private readonly string _lib;
    private readonly string _hold;
    private readonly string _show;

    public MoverTests()
    {
        _lib = Path.Combine(_top, "tv");
        _hold = Path.Combine(_top, "holding");
        _show = Path.Combine(_lib, "Show");
        Directory.CreateDirectory(Path.Combine(_show, "Season 1"));
        File.WriteAllText(Path.Combine(_show, "Season 1", "e1.mkv"), "episode one");
        File.WriteAllText(Path.Combine(_show, "Season 1", "e2.mkv"), "episode two");
    }

    public void Dispose() => Directory.Delete(_top, true);

    private string[] Roots => new[] { _lib };

    [Fact]
    public void PracticeModeChangesNothingAndSaysWhatItWouldDo()
    {
        var r = Mover.Move(_show, Roots, _hold, true);
        Assert.Equal(MoveOutcome.WouldMove, r.Outcome);
        Assert.Equal(2, r.Files);
        Assert.Contains("nothing was moved", r.Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(Path.Combine(_show, "Season 1", "e1.mkv")));
        Assert.False(Directory.Exists(_hold));
    }

    [Fact]
    public void AMoveKeepsEveryFileAndDeletesNothing()
    {
        var r = Mover.Move(_show, Roots, _hold, false);
        Assert.Equal(MoveOutcome.Moved, r.Outcome);
        Assert.False(Directory.Exists(_show));
        var moved = Directory.GetFiles(_hold, "*", SearchOption.AllDirectories).OrderBy(f => f).ToArray();
        Assert.Equal(2, moved.Length);
        Assert.Equal("episode one", File.ReadAllText(moved[0]));
        Assert.Contains("Nothing was deleted", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ATakenNameGetsANumberInsteadOfBeingReplaced()
    {
        Directory.CreateDirectory(Path.Combine(_hold, "Show"));
        File.WriteAllText(Path.Combine(_hold, "Show", "old.txt"), "keep me");
        var r = Mover.Move(_show, Roots, _hold, false);
        Assert.EndsWith("Show (2)", r.To, StringComparison.Ordinal);
        Assert.Equal("keep me", File.ReadAllText(Path.Combine(_hold, "Show", "old.txt")));
    }

    [Fact]
    public void PutBackReturnsTheFolderUnlessSomethingIsThere()
    {
        var moved = Mover.Move(_show, Roots, _hold, false);
        var back = Mover.PutBack(_show, moved.To);
        Assert.Equal(MoveOutcome.Moved, back.Outcome);
        Assert.True(File.Exists(Path.Combine(_show, "Season 1", "e2.mkv")));
        var again = Mover.PutBack(_show, moved.To);
        Assert.Equal(MoveOutcome.Refused, again.Outcome);
        Directory.CreateDirectory(Path.Combine(_hold, "Other"));
        Assert.Equal(MoveOutcome.Refused, Mover.PutBack(_show, Path.Combine(_hold, "Other")).Outcome);
    }

    [Theory]
    [InlineData("")]
    [InlineData("relative/holding")]
    public void ANeededHoldingFolderIsRefusedWithAPlainMessage(string holding)
    {
        var r = Mover.Move(_show, Roots, holding, false);
        Assert.Equal(MoveOutcome.Refused, r.Outcome);
        Assert.Contains("holding folder", r.Message, StringComparison.Ordinal);
        Assert.True(Directory.Exists(_show));
    }

    [Fact]
    public void AHoldingFolderInsideALibraryIsRefused()
        => Assert.Equal(MoveOutcome.Refused, Mover.Move(_show, Roots, Path.Combine(_lib, "holding"), false).Outcome);

    [Fact]
    public void ALibraryInsideTheHoldingFolderIsRefused()
        => Assert.Equal(MoveOutcome.Refused, Mover.Move(_show, Roots, _top, false).Outcome);

    [Fact]
    public void AWholeLibraryIsNeverMoved()
    {
        var r = Mover.Move(_lib, Roots, _hold, false);
        Assert.Equal(MoveOutcome.Refused, r.Outcome);
        Assert.True(Directory.Exists(_show));
    }

    [Fact]
    public void AFolderOutsideEveryLibraryIsLeftAlone()
    {
        var other = Path.Combine(_top, "elsewhere", "Show");
        Directory.CreateDirectory(other);
        Assert.Equal(MoveOutcome.Refused, Mover.Move(other, Roots, _hold, false).Outcome);
        Assert.True(Directory.Exists(other));
    }

    [Fact]
    public void AFolderThatIsGoneIsRefused()
        => Assert.Equal(MoveOutcome.Refused, Mover.Move(Path.Combine(_lib, "Gone"), Roots, _hold, false).Outcome);

    [Fact]
    public void AFolderWithASimilarNamePrefixIsNotMistakenForInsideALibrary()
    {
        var lookalike = Path.Combine(_top, "tv2", "Show");
        Directory.CreateDirectory(lookalike);
        Assert.Equal(MoveOutcome.Refused, Mover.Move(lookalike, Roots, _hold, false).Outcome);
    }
}

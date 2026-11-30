using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Jellyfin.Plugin.PlaybackEndingActions.Configuration;
using Xunit;

namespace Jellyfin.Plugin.PlaybackEndingActions.Tests;

public class RulesTests
{
    private static EpisodeFacts Ep(int season, params string[] playedBy) => new() { Season = season, PlayedBy = new HashSet<string>(playedBy) };

    [Fact]
    public void NothingIsFinishedForNobody()
        => Assert.False(FinishRules.IsFinished(new[] { Ep(1, "a"), Ep(1, "a") }, Array.Empty<string>(), 2));

    [Fact]
    public void ASeriesIsFinishedWhenEveryChosenPersonWatchedEveryEpisode()
        => Assert.True(FinishRules.IsFinished(new[] { Ep(1, "a", "b"), Ep(1, "a", "b") }, new[] { "a", "b" }, 2));

    [Fact]
    public void OneChosenPersonWhoHasNotFinishedStopsIt()
        => Assert.False(FinishRules.IsFinished(new[] { Ep(1, "a", "b"), Ep(1, "a") }, new[] { "a", "b" }, 2));

    [Fact]
    public void SpecialsDoNotCount()
        => Assert.True(FinishRules.IsFinished(new[] { Ep(1, "a"), Ep(1, "a"), Ep(0) }, new[] { "a" }, 2));

    [Fact]
    public void ATooShortSeriesIsNotOffered()
        => Assert.False(FinishRules.IsFinished(new[] { Ep(1, "a") }, new[] { "a" }, 2));

    [Fact]
    public void TheDefaultsChangeNothing()
    {
        var c = new PluginConfiguration();
        Assert.True(c.PracticeMode);
        Assert.Empty(c.People);
        Assert.Equal(string.Empty, c.HoldingFolder);
        Assert.Equal(2, c.FewestEpisodes);
    }

    [Fact]
    public void KeptSeriesComeBackWhenNewEpisodesArriveAndOfferedOnesGoWhenNoLongerFinished()
    {
        var s = new State();
        s.Series["k"] = new SeriesRecord { Id = "k", Name = "K", Episodes = 10, Status = "Kept" };
        s.Series["o"] = new SeriesRecord { Id = "o", Name = "O", Episodes = 5, Status = "Offered" };
        s.Series["m"] = new SeriesRecord { Id = "m", Name = "M", Episodes = 5, Status = "Moved" };
        StateStore.Merge(s, new[] { new SeriesRecord { Id = "k", Name = "K", Episodes = 12 }, new SeriesRecord { Id = "n", Name = "N", Episodes = 3 } }, DateTimeOffset.UnixEpoch);
        Assert.Equal("Offered", s.Series["k"].Status);
        Assert.Equal("Offered", s.Series["n"].Status);
        Assert.False(s.Series.ContainsKey("o"));
        Assert.Equal("Moved", s.Series["m"].Status);
    }

    [Fact]
    public void TheStateFileKeepsTheList()
    {
        var path = Path.Combine(Path.GetTempPath(), "pea-" + Guid.NewGuid().ToString("N"), "state.json");
        new StateStore(path).Update(s => s.Series["a"] = new SeriesRecord { Id = "a", Name = "Alpha" });
        Assert.Equal("Alpha", new StateStore(path).Load().Series["a"].Name);
        Directory.Delete(Path.GetDirectoryName(path)!, true);
    }
}

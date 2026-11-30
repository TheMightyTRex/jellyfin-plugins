using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Xunit;

namespace Jellyfin.Plugin.DirectPlayAdvisor.Tests;

public class CheckerTests
{
    private sealed class Fake : IPlayDecider
    {
        public int Calls { get; private set; }

        public Verdict Decide(TitleToCheck title, DeviceToCheck device)
        {
            Calls++;
            return device.DeviceName switch
            {
                "Roku" => new Verdict(PlayMethod.Transcode, "VideoCodecNotSupported, AudioCodecNotSupported"),
                "Phone" => new Verdict(PlayMethod.DirectStream, "ContainerNotSupported"),
                _ => new Verdict(PlayMethod.DirectPlay, string.Empty)
            };
        }
    }

    private static DeviceToCheck Device(string name, object? profile = null) => new() { UserId = "u", UserName = "Sam", DeviceId = name, DeviceName = name, Profile = profile ?? new object() };

    private static readonly TitleToCheck Film = new() { Id = "a", Title = "Dune", Kind = "Film" };

    [Fact]
    public void ADeviceThatPlaysTheTitleAsItIsGivesNoFinding()
    {
        var r = new Checker(new Fake()).Check(Film, new[] { Device("Telly") }, DateTimeOffset.UnixEpoch);
        Assert.Empty(r.Findings);
        Assert.Equal(1, r.DevicesChecked);
    }

    [Fact]
    public void ADeviceThatConvertsTheTitleGivesAFindingWithReasonsInWords()
    {
        var r = new Checker(new Fake()).Check(Film, new[] { Device("Roku"), Device("Telly") }, DateTimeOffset.UnixEpoch);
        var f = Assert.Single(r.Findings);
        Assert.Equal("Transcode", f.Method);
        Assert.Equal(2, f.Reasons.Count);
        Assert.Contains("the video format is not supported", f.Reasons);
        Assert.True(Checker.Converts(r));
    }

    [Fact]
    public void ADeviceWithNoProfileIsNotKnownAndIsNeverAskedOrCountedAsPlaying()
    {
        var fake = new Fake();
        var device = Device("Telly");
        device.Profile = null;
        var r = new Checker(fake).Check(Film, new[] { device }, DateTimeOffset.UnixEpoch);
        Assert.Equal(0, fake.Calls);
        Assert.Equal("Unknown", Assert.Single(r.Findings).Method);
        Assert.False(Checker.Converts(r));
    }

    [Fact]
    public void RepackingAloneIsNotConvertingAndIsNotTagged()
    {
        var r = new Checker(new Fake()).Check(Film, new[] { Device("Phone") }, DateTimeOffset.UnixEpoch);
        Assert.False(Checker.Converts(r));
        var run = Checker.Summarise(new[] { r }, 1, DateTimeOffset.UnixEpoch, "now", 1);
        Assert.Equal(0, run.Transcode);
        Assert.Equal(1, run.DirectStream);
    }

    [Fact]
    public void ARunChecksNeverCheckedTitlesFirstThenTheOldest()
    {
        var known = new Dictionary<string, TitleRecord>
        {
            ["old"] = new() { Id = "old", CheckedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) },
            ["new"] = new() { Id = "new", CheckedAt = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero) }
        };
        var picked = Checker.Pick(new[] { "new", "old", "fresh" }, s => s, known, 2);
        Assert.Equal(new[] { "fresh", "old" }, picked);
    }

    [Fact]
    public void ARunStopsWhenCancelled()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.Throws<OperationCanceledException>(() => new Checker(new Fake()).Run(new[] { Film }, new[] { Device("Roku") }, () => DateTimeOffset.UnixEpoch, null, cts.Token));
    }

    [Fact]
    public void ARunSavesEachTitleAsItGoes()
    {
        var saved = new List<string>();
        var done = new Checker(new Fake()).Run(new[] { Film, new TitleToCheck { Id = "b", Title = "Arrival" } }, new[] { Device("Roku") }, () => DateTimeOffset.UnixEpoch, r => saved.Add(r.Id), CancellationToken.None);
        Assert.Equal(new[] { "a", "b" }, saved);
        Assert.Equal(2, done.Count);
    }

    [Fact]
    public void TheStateFileKeepsWhatWasChecked()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "dpa-" + Guid.NewGuid().ToString("N"), "state.json");
        var store = new StateStore(path);
        store.Update(s => s.Titles["a"] = new TitleRecord { Id = "a", Title = "Dune" });
        Assert.Equal("Dune", new StateStore(path).Load().Titles["a"].Title);
        System.IO.Directory.Delete(System.IO.Path.GetDirectoryName(path)!, true);
    }
}

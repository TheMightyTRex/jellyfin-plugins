using System.Linq;
using Jellyfin.Plugin.DirectPlayAdvisor.Configuration;
using Xunit;

namespace Jellyfin.Plugin.DirectPlayAdvisor.Tests;

public class ReasonsAndConfigTests
{
    [Fact]
    public void NoReasonGivesNoWords()
    {
        Assert.Empty(Reasons.Words(null));
        Assert.Empty(Reasons.Words("0"));
        Assert.Empty(Reasons.Words("None"));
    }

    [Fact]
    public void ReasonsAreWrittenInPlainWordsWithoutRepeats()
    {
        Assert.Equal(new[] { "the sound format is not supported" }, Reasons.Words("AudioCodecNotSupported, AudioCodecNotSupported"));
    }

    [Fact]
    public void AReasonThisVersionDoesNotKnowIsStillReadable()
    {
        Assert.Equal(new[] { "some new reason" }, Reasons.Words("SomeNewReason"));
    }

    [Fact]
    public void ReasonsJoinIntoOneSentencePart()
    {
        Assert.Equal("a, b and c", Reasons.Join(new[] { "a", "b", "c" }));
        Assert.Equal("a", Reasons.Join(new[] { "a" }));
        Assert.False(string.IsNullOrEmpty(Reasons.Join(new string[0])));
    }

    [Fact]
    public void NothingInTheLibraryChangesByDefault()
    {
        var c = new PluginConfiguration();
        Assert.False(c.TagTitles);
        Assert.True(c.AllPeople);
        Assert.Equal(500, c.TitlesPerRun);
        Assert.Empty(c.IgnoredDevices);
    }

    [Fact]
    public void EveryReasonWordFollowsTheWritingRules()
    {
        var all = new[] { "ContainerNotSupported", "VideoCodecNotSupported", "AudioCodecNotSupported", "SubtitleCodecNotSupported", "VideoRangeTypeNotSupported" }.SelectMany(n => Reasons.Words(n));
        Assert.All(all, w => Assert.DoesNotContain("\u2014", w));
    }
}

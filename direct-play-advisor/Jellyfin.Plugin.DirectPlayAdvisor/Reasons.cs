using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.DirectPlayAdvisor;

/// <summary>Says in plain words why Jellyfin converts a title. Works on the names of Jellyfin's reasons, so it needs no particular Jellyfin version.</summary>
public static class Reasons
{
    private static readonly Dictionary<string, string> _words = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ContainerNotSupported"] = "the file type is not supported",
        ["VideoCodecNotSupported"] = "the video format is not supported",
        ["AudioCodecNotSupported"] = "the sound format is not supported",
        ["SubtitleCodecNotSupported"] = "the subtitle format is not supported, so subtitles are burned into the picture",
        ["AudioIsExternal"] = "the sound track is in a separate file",
        ["SecondaryAudioNotSupported"] = "the chosen sound track is not supported",
        ["VideoProfileNotSupported"] = "the video profile is not supported",
        ["VideoLevelNotSupported"] = "the video level is too high",
        ["VideoResolutionNotSupported"] = "the picture is larger than the device plays",
        ["VideoBitDepthNotSupported"] = "the picture colour depth is not supported",
        ["VideoFramerateNotSupported"] = "the frame rate is not supported",
        ["RefFramesNotSupported"] = "the video uses more reference frames than the device plays",
        ["AnamorphicVideoNotSupported"] = "the picture shape (anamorphic) is not supported",
        ["InterlacedVideoNotSupported"] = "interlaced video is not supported",
        ["AudioChannelsNotSupported"] = "the sound has more channels than the device plays",
        ["AudioProfileNotSupported"] = "the sound profile is not supported",
        ["AudioSampleRateNotSupported"] = "the sound sample rate is not supported",
        ["AudioBitDepthNotSupported"] = "the sound bit depth is not supported",
        ["ContainerBitrateExceedsLimit"] = "the file needs more bandwidth than the limit allows",
        ["VideoBitrateNotSupported"] = "the video bitrate is too high",
        ["AudioBitrateNotSupported"] = "the sound bitrate is too high",
        ["UnknownVideoStreamInfo"] = "the video details are not known",
        ["UnknownAudioStreamInfo"] = "the sound details are not known",
        ["DirectPlayError"] = "the device could not play the file as it is",
        ["VideoRangeTypeNotSupported"] = "the picture range (HDR or Dolby Vision) is not supported",
        ["VideoCodecTagNotSupported"] = "the video tag is not supported",
        ["StreamCountExceedsLimit"] = "the file has more streams than the device plays"
    };

    /// <summary>The reasons in a list of Jellyfin's reason names (such as "VideoCodecNotSupported, AudioCodecNotSupported"), in words, without repeats.</summary>
    public static IReadOnlyList<string> Words(string? names)
    {
        if (string.IsNullOrWhiteSpace(names) || string.Equals(names.Trim(), "0", StringComparison.Ordinal) || string.Equals(names.Trim(), "None", StringComparison.OrdinalIgnoreCase))
        {
            return Array.Empty<string>();
        }

        return names.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(n => _words.TryGetValue(n, out var w) ? w : Spaced(n))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static string Spaced(string name)
    {
        var text = System.Text.RegularExpressions.Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();
        return text;
    }

    /// <summary>Joins reasons into one sentence part, such as "the video format is not supported and the sound format is not supported".</summary>
    public static string Join(IReadOnlyList<string> reasons) => reasons.Count switch
    {
        0 => "no reason given by the device profile",
        1 => reasons[0],
        _ => string.Join(", ", reasons.Take(reasons.Count - 1)) + " and " + reasons[^1]
    };
}

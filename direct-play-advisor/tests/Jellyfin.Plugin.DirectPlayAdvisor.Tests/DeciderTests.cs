using Jellyfin.Data.Enums;
using MediaBrowser.Model.MediaInfo;
using System;
using System.Linq;
using MediaBrowser.Model.Dlna;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Jellyfin.Plugin.DirectPlayAdvisor.Tests;

/// <summary>Runs Jellyfin's own stream builder with a made-up device, so the prediction is the one Jellyfin makes at play time.</summary>
public class DeciderTests
{
    private sealed class Encoder : ITranscoderSupport
    {
        public bool CanEncodeToAudioCodec(string codec) => true;

        public bool CanExtractSubtitles(string codec) => true;

        public bool CanEncodeToSubtitleCodec(string codec) => true;
    }

    private static DeviceToCheck Device() => new()
    {
        DeviceId = "d",
        DeviceName = "Test telly",
        Profile = new DeviceProfile
        {
            MaxStreamingBitrate = 20_000_000,
            DirectPlayProfiles = new[] { new DirectPlayProfile { Container = "mp4", VideoCodec = "h264", AudioCodec = "aac", Type = DlnaProfileType.Video } },
            TranscodingProfiles = new[]
            {
                new TranscodingProfile { Container = "ts", Type = DlnaProfileType.Video, VideoCodec = "h264", AudioCodec = "aac", Protocol = MediaStreamProtocol.hls, Context = EncodingContext.Streaming }
            }
        }
    };

    private static TitleToCheck Title(string container, string video, string audio) => new()
    {
        Id = Guid.NewGuid().ToString("N"),
        Title = "T",
        Source = new MediaSourceInfo
        {
            Id = "s",
            Container = container,
            Protocol = MediaProtocol.File,
            SupportsDirectPlay = true,
            SupportsDirectStream = true,
            SupportsTranscoding = true,
            RunTimeTicks = TimeSpan.FromMinutes(90).Ticks,
            Bitrate = 4_000_000,
            MediaStreams = new System.Collections.Generic.List<MediaStream>
            {
                new() { Type = MediaStreamType.Video, Codec = video, Index = 0, Width = 1920, Height = 1080, BitDepth = 8, Profile = "High", Level = 41, IsInterlaced = false, RealFrameRate = 24, AverageFrameRate = 24 },
                new() { Type = MediaStreamType.Audio, Codec = audio, Index = 1, Channels = 2, SampleRate = 48000, IsDefault = true }
            }
        }
    };

    [Fact]
    public void AFileTheDeviceCanPlayIsDirectPlay()
    {
        var v = new JellyfinDecider(new Encoder(), NullLoggerFactory.Instance).Decide(Title("mp4", "h264", "aac"), Device());
        Assert.Equal(PlayMethod.DirectPlay, v.Method);
    }

    [Fact]
    public void AVideoFormatTheDeviceCannotPlayIsConvertedWithAReason()
    {
        var v = new JellyfinDecider(new Encoder(), NullLoggerFactory.Instance).Decide(Title("mkv", "hevc", "aac"), Device());
        Assert.Equal(PlayMethod.Transcode, v.Method);
        Assert.Contains("VideoCodecNotSupported", v.ReasonNames);
        Assert.Contains("the video format is not supported", Reasons.Words(v.ReasonNames));
    }

    [Fact]
    public void ADeviceWithNoProfileIsNotKnown()
    {
        var d = Device();
        d.Profile = null;
        Assert.Equal(PlayMethod.Unknown, new JellyfinDecider(new Encoder(), NullLoggerFactory.Instance).Decide(Title("mp4", "h264", "aac"), d).Method);
    }
}

using System;
using System.Collections.Generic;
using MediaBrowser.Model.Dto;

namespace Jellyfin.Plugin.DirectPlayAdvisor;

/// <summary>What Jellyfin would do with a title on a device.</summary>
public enum PlayMethod
{
    /// <summary>The device plays the file as it is.</summary>
    DirectPlay,

    /// <summary>The picture is used as it is; the sound or the container is repacked.</summary>
    DirectStream,

    /// <summary>Jellyfin converts the picture while it plays.</summary>
    Transcode,

    /// <summary>The device has told Jellyfin nothing about what it plays, so nothing can be said.</summary>
    Unknown
}

/// <summary>A person's device, with what its app told Jellyfin it can play.</summary>
public sealed class DeviceToCheck
{
    public string UserId { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string DeviceId { get; set; } = string.Empty;

    public string DeviceName { get; set; } = string.Empty;

    /// <summary>Gets or sets what the app reported, as Jellyfin keeps it. Null when the app reported nothing.</summary>
    public object? Profile { get; set; }
}

/// <summary>A film or episode to check.</summary>
public sealed class TitleToCheck
{
    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Series { get; set; } = string.Empty;

    public string Kind { get; set; } = string.Empty;

    public MediaSourceInfo? Source { get; set; }
}

/// <summary>What Jellyfin would do, and why.</summary>
public sealed record Verdict(PlayMethod Method, string ReasonNames);

/// <summary>Asks Jellyfin what would happen. Replaced in the tests.</summary>
public interface IPlayDecider
{
    Verdict Decide(TitleToCheck title, DeviceToCheck device);
}

/// <summary>One device that would not play a title as it is.</summary>
public sealed class Finding
{
    public string UserName { get; set; } = string.Empty;

    public string DeviceName { get; set; } = string.Empty;

    public string Method { get; set; } = string.Empty;

    public List<string> Reasons { get; set; } = new();
}

/// <summary>What the last check found for one title.</summary>
public sealed class TitleRecord
{
    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Series { get; set; } = string.Empty;

    public string Kind { get; set; } = string.Empty;

    public DateTimeOffset CheckedAt { get; set; }

    public int DevicesChecked { get; set; }

    public List<Finding> Findings { get; set; } = new();
}

/// <summary>What the last run did.</summary>
public sealed class RunRecord
{
    public DateTimeOffset At { get; set; }

    public string Why { get; set; } = string.Empty;

    public int Titles { get; set; }

    public int Devices { get; set; }

    public int Transcode { get; set; }

    public int DirectStream { get; set; }

    public int Unknown { get; set; }

    public int Tagged { get; set; }

    public int Untagged { get; set; }

    public double Seconds { get; set; }

    public string Problem { get; set; } = string.Empty;
}

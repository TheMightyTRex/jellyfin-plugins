using System;
using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.DirectPlayAdvisor.Configuration;

/// <summary>The settings on the plug-in's page.</summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>The most titles one run may check.</summary>
    public const int TitlesDefault = 500;

    /// <summary>Gets or sets a value indicating whether every person is checked. When false, only <see cref="People"/>.</summary>
    public bool AllPeople { get; set; } = true;

    /// <summary>Gets or sets the people to check when not everyone is, by Jellyfin user id.</summary>
    public string[] People { get; set; } = Array.Empty<string>();

    /// <summary>Gets or sets device names to leave out, one per entry.</summary>
    public string[] IgnoredDevices { get; set; } = Array.Empty<string>();

    /// <summary>Gets or sets the most titles one run checks: 100 to 5000.</summary>
    public int TitlesPerRun { get; set; } = TitlesDefault;

    /// <summary>Gets or sets a value indicating whether a title that would be converted gets the tag. Inactive by default: nothing in the library changes.</summary>
    public bool TagTitles { get; set; }
}

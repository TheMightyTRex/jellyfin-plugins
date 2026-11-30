using System;
using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.PlaybackEndingActions.Configuration;

/// <summary>The settings on the plug-in's page.</summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Gets or sets the people whose watching counts, by Jellyfin user id. Empty until chosen: nothing is found for nobody.</summary>
    public string[] People { get; set; } = Array.Empty<string>();

    /// <summary>Gets or sets the holding folder, with its full path. It must be outside every library and on the same disk.</summary>
    public string HoldingFolder { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether a move only says what it would do. Active by default.</summary>
    public bool PracticeMode { get; set; } = true;

    /// <summary>Gets or sets the fewest episodes a series needs before it can count as finished.</summary>
    public int FewestEpisodes { get; set; } = 2;
}

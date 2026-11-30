using System;
using System.Collections.Generic;
using System.Globalization;
using Jellyfin.Plugin.PlaybackEndingActions.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.PlaybackEndingActions;

/// <summary>Playback ending actions: when the people you choose have watched every episode of a series, offers to keep it or move it to a holding folder.</summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    /// <summary>The plug-in id.</summary>
    public const string PluginId = "a7b23c4c-fb6f-469d-a74c-6bca04736dae";

    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public static Plugin? Instance { get; private set; }

    public override string Name => "Playback ending actions";

    public override Guid Id => Guid.Parse(PluginId);

    public override string Description => "When the people you choose have watched every episode of a series, offers to keep it or move it to a holding folder. It never deletes anything.";

    public IEnumerable<PluginPageInfo> GetPages()
    {
        yield return new PluginPageInfo
        {
            Name = Name,
            EmbeddedResourcePath = string.Format(CultureInfo.InvariantCulture, "{0}.Configuration.configPage.html", GetType().Namespace)
        };
    }
}

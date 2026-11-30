using System;
using System.Collections.Generic;
using System.Globalization;
using Jellyfin.Plugin.DirectPlayAdvisor.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.DirectPlayAdvisor;

/// <summary>Direct play advisor: lists the films and episodes Jellyfin would convert while they play, for each person's devices.</summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    /// <summary>The plug-in id.</summary>
    public const string PluginId = "4185044d-0452-4cf8-ab0a-fd538361bb61";

    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public static Plugin? Instance { get; private set; }

    public override string Name => "Direct play advisor";

    public override Guid Id => Guid.Parse(PluginId);

    public override string Description => "Shows which films and episodes Jellyfin would convert while they play on each person's devices, and why. It only reads: it never changes a file.";

    public IEnumerable<PluginPageInfo> GetPages()
    {
        yield return new PluginPageInfo
        {
            Name = Name,
            EmbeddedResourcePath = string.Format(CultureInfo.InvariantCulture, "{0}.Configuration.configPage.html", GetType().Namespace)
        };
    }
}

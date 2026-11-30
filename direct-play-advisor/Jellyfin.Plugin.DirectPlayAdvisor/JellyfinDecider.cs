using System;
using MediaBrowser.Model.Dlna;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.DirectPlayAdvisor;

/// <summary>Asks Jellyfin's own stream builder what it would do with a title on a device: the same decision it makes at play time.</summary>
public sealed class JellyfinDecider : IPlayDecider
{
    private readonly StreamBuilder _builder;

    public JellyfinDecider(MediaBrowser.Model.Dlna.ITranscoderSupport encoder, ILoggerFactory loggerFactory)
    {
        _builder = new StreamBuilder(encoder, loggerFactory.CreateLogger<StreamBuilder>());
    }

    public Verdict Decide(TitleToCheck title, DeviceToCheck device)
    {
        if (device.Profile is not DeviceProfile profile || title.Source is null)
        {
            return new Verdict(PlayMethod.Unknown, string.Empty);
        }

        try
        {
            var info = _builder.GetOptimalVideoStream(new MediaOptions
            {
                ItemId = Guid.TryParse(title.Id, out var id) ? id : Guid.Empty,
                MediaSources = new[] { title.Source },
                Profile = profile,
                DeviceId = device.DeviceId
            });
            if (info is null)
            {
                return new Verdict(PlayMethod.Unknown, string.Empty);
            }

            var method = info.PlayMethod.ToString();
            var names = info.TranscodeReasons.ToString();
            return method switch
            {
                "DirectPlay" => new Verdict(PlayMethod.DirectPlay, string.Empty),
                "DirectStream" => new Verdict(PlayMethod.DirectStream, names),
                "Transcode" => new Verdict(PlayMethod.Transcode, names),
                _ => new Verdict(PlayMethod.Unknown, string.Empty)
            };
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException or NullReferenceException)
        {
            return new Verdict(PlayMethod.Unknown, string.Empty);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.PlaybackEndingActions.Tasks;

/// <summary>Find finished series, in Jellyfin's Scheduled Tasks: every night at 04:10. It only reads.</summary>
public class FindFinishedTask : IScheduledTask
{
    private readonly EndingService _service;

    public FindFinishedTask(EndingService service)
    {
        _service = service;
    }

    public string Name => "Find finished series";

    public string Key => "PlaybackEndingActionsFind";

    public string Description => "Finds the series that the people you choose have watched to the end, and lists them on the Playback ending actions page. Reads only; moves nothing.";

    public string Category => "Playback ending actions";

    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        var run = await _service.RunAsync(progress, cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(run.Problem))
        {
            throw new InvalidOperationException("Find finished series did not finish: " + run.Problem);
        }
    }

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        yield return new TaskTriggerInfo
        {
            Type = TaskTriggerInfoType.DailyTrigger,
            TimeOfDayTicks = new TimeSpan(4, 10, 0).Ticks,
            MaxRuntimeTicks = TimeSpan.FromMinutes(30).Ticks
        };
    }
}

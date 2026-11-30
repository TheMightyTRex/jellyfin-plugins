using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.DirectPlayAdvisor.Tasks;

/// <summary>Check direct play, in Jellyfin's Scheduled Tasks: every night at 03:40, for at most 30 minutes.</summary>
public class CheckDirectPlayTask : IScheduledTask
{
    private readonly AdvisorService _service;

    public CheckDirectPlayTask(AdvisorService service)
    {
        _service = service;
    }

    public string Name => "Check direct play";

    public string Key => "DirectPlayAdvisorCheck";

    public string Description => "Asks Jellyfin what would happen to each film and episode on each person's devices, and keeps the ones that would be converted while they play. Reads only; changes no file.";

    public string Category => "Direct play advisor";

    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        var run = await _service.RunAsync("scheduled", progress, cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(run.Problem))
        {
            throw new InvalidOperationException("Check direct play did not finish: " + run.Problem);
        }
    }

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        yield return new TaskTriggerInfo
        {
            Type = TaskTriggerInfoType.DailyTrigger,
            TimeOfDayTicks = new TimeSpan(3, 40, 0).Ticks,
            MaxRuntimeTicks = TimeSpan.FromMinutes(30).Ticks
        };
    }
}

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.DirectPlayAdvisor.Tasks;
using MediaBrowser.Common.Api;
using MediaBrowser.Model.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.DirectPlayAdvisor.Api;

/// <summary>What the settings page reads and does. Administrators only.</summary>
[ApiController]
[Route("DirectPlayAdvisor")]
[Authorize(Policy = Policies.RequiresElevation)]
[Produces("application/json")]
public class DirectPlayAdvisorController : ControllerBase
{
    private readonly AdvisorService _service;
    private readonly ITaskManager _tasks;

    public DirectPlayAdvisorController(AdvisorService service, ITaskManager tasks)
    {
        _service = service;
        _tasks = tasks;
    }

    /// <summary>The last run, the people and the titles that would be converted, converted first, then by series.</summary>
    [HttpGet("Status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<object> Status()
    {
        var state = _service.Store.Load();
        var rows = state.Titles.Values
            .Where(t => t.Findings.Count > 0)
            .OrderByDescending(t => Checker.Converts(t))
            .ThenBy(t => t.Series, StringComparer.OrdinalIgnoreCase)
            .ThenBy(t => t.Title, StringComparer.OrdinalIgnoreCase)
            .Take(1000)
            .ToList();
        return new
        {
            Tag = Checker.Tag,
            LastRun = state.LastRun,
            Running = _service.Running,
            Checked = state.Titles.Count,
            Listed = rows.Count,
            Users = _service.AllUsers().Select(u => new { u.Id, u.Name }).OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
            Titles = rows
        };
    }

    /// <summary>Starts a check now, in the background.</summary>
    [HttpPost("Check")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public ActionResult Check()
    {
        _ = Task.Run(() => _service.RunAsync("now", null, CancellationToken.None));
        return Accepted();
    }

    /// <summary>The scheduled task, so the page can link to it.</summary>
    [HttpGet("Task")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<object> TaskInfo()
    {
        var t = _tasks.ScheduledTasks.FirstOrDefault(x => x.ScheduledTask.Key == new CheckDirectPlayTask(_service).Key);
        return new { Id = t?.Id ?? string.Empty };
    }
}

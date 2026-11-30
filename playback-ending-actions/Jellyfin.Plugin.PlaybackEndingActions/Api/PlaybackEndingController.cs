using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.PlaybackEndingActions.Api;

/// <summary>What the settings page reads and does. Administrators only.</summary>
[ApiController]
[Route("PlaybackEndingActions")]
[Authorize(Policy = Policies.RequiresElevation)]
[Produces("application/json")]
public class PlaybackEndingController : ControllerBase
{
    private readonly EndingService _service;

    public PlaybackEndingController(EndingService service)
    {
        _service = service;
    }

    /// <summary>The last check, the people and every series on the list.</summary>
    [HttpGet("Status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<object> Status()
    {
        var state = _service.Store.Load();
        return new
        {
            state.LastRun,
            Running = _service.Running,
            Users = _service.AllUsers().Select(u => new { u.Id, u.Name }).OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
            Series = state.Series.Values.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToList()
        };
    }

    /// <summary>Checks now, in the background.</summary>
    [HttpPost("Check")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public ActionResult Check()
    {
        _ = Task.Run(() => _service.RunAsync(null, CancellationToken.None));
        return Accepted();
    }

    /// <summary>Keeps, moves or puts back one series. The answer is a plain sentence.</summary>
    [HttpPost("Act")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<object> Act([FromQuery] string id, [FromQuery] string action)
    {
        var said = action switch
        {
            "keep" => _service.Keep(id),
            "move" => _service.Move(id),
            "putback" => _service.PutBack(id),
            _ => "That action is not known."
        };
        return new { Said = said };
    }
}

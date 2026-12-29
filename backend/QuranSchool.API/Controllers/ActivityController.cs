using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranSchool.API.Abstractions;
using QuranSchool.Application.Features.Activity.Get;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.API.Controllers;

/// <summary>The activity log can only be read. Nobody can change it here.</summary>
[Authorize(Roles = RoleNames.Admin)]
[Route(ApiRoutes.Activity.BaseRoute)]
public class ActivityController : ApiController
{
    private readonly ISender _sender;

    public ActivityController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// What the admins added, changed and deleted in the last year, the newest first.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedList<ActivityResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Get(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new GetActivityQuery(page, pageSize), cancellationToken);
        return HandleResult(result);
    }
}

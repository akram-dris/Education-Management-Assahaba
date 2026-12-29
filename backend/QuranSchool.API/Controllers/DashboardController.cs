using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranSchool.API.Abstractions;
using QuranSchool.Application.Features.Dashboard.Get;

namespace QuranSchool.API.Controllers;

[Authorize(Roles = RoleNames.Admin)]
[Route(ApiRoutes.Dashboard.BaseRoute)]
public class DashboardController : ApiController
{
    private readonly ISender _sender;

    public DashboardController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// The size of the school, and what an admin still has to set up.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(DashboardResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetDashboardQuery(), cancellationToken);
        return HandleResult(result);
    }
}

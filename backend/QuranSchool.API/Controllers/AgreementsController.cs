using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranSchool.API.Abstractions;
using QuranSchool.Application.Features.Agreements;

namespace QuranSchool.API.Controllers;

/// <summary>What the parents decided. Admins can only read it.</summary>
[Authorize(Roles = RoleNames.Admin)]
[Route(ApiRoutes.Agreements.BaseRoute)]
public class AgreementsController : ApiController
{
    private readonly ISender _sender;

    public AgreementsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// The newest decision about each child, and the parents who did not answer yet.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<ChildAgreementResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetAgreementsQuery(), cancellationToken);
        return HandleResult(result);
    }
}

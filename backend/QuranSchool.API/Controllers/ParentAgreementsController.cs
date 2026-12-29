using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranSchool.API.Abstractions;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Features.Agreements;

namespace QuranSchool.API.Controllers;

/// <summary>The decisions of the authenticated parent about their own children.</summary>
[Authorize(Roles = RoleNames.Parent)]
[Route(ApiRoutes.Parents.BaseRoute)]
public class ParentAgreementsController : ApiController
{
    private readonly ISender _sender;
    private readonly IUserContext _userContext;

    public ParentAgreementsController(ISender sender, IUserContext userContext)
    {
        _sender = sender;
        _userContext = userContext;
    }

    /// <summary>
    /// The children of the parent, and what was decided about each of them.
    /// </summary>
    [HttpGet(ApiRoutes.Parents.Agreements)]
    [ProducesResponseType(typeof(MyAgreementsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetMyAgreementsQuery(_userContext.UserId), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Agrees for one or more children. Nothing is saved when one of them is not allowed.
    /// </summary>
    [HttpPost(ApiRoutes.Parents.Agreements)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Agree([FromBody] AgreeRequest request, CancellationToken cancellationToken)
    {
        var command = new AgreeCommand(_userContext.UserId, request.Children, request.TextVersion, request.Language);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Refuses. Without a child, only the refusal is kept.
    /// </summary>
    [HttpPost(ApiRoutes.Parents.RefuseAgreement)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Refuse([FromBody] RefuseRequest request, CancellationToken cancellationToken)
    {
        var command = new RefuseCommand(
            _userContext.UserId, request.AgreementId, request.StudentId, request.TextVersion, request.Language);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Withdraws an agreement. The child is logged out and can no longer log in.
    /// </summary>
    [HttpPost(ApiRoutes.Parents.WithdrawAgreement)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Withdraw(Guid agreementId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new WithdrawCommand(_userContext.UserId, agreementId), cancellationToken);
        return HandleResult(result);
    }
}

public record AgreeRequest(List<AgreedChild> Children, int TextVersion, string Language);

public record RefuseRequest(int TextVersion, string Language, Guid? AgreementId = null, Guid? StudentId = null);

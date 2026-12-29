using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranSchool.API.Abstractions;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Auth.Logout;
using QuranSchool.Application.Features.Auth.Refresh;

namespace QuranSchool.API.Controllers;

[Route(ApiRoutes.Auth.BaseRoute)]
public class AuthController : ApiController
{
    private readonly ISender _sender;

    public AuthController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Authenticates a user and returns a JWT token.
    /// </summary>
    /// <param name="command">The login credentials.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A JWT token and user details if successful.</returns>
    /// <response code="200">Returns the token and user details.</response>
    /// <response code="401">If the credentials are invalid.</response>
    /// <response code="429">After too many wrong passwords.</response>
    [AllowAnonymous]
    [HttpPost(ApiRoutes.Auth.Login)]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Continues the session of a phone that stays logged in, without the password.
    /// </summary>
    /// <param name="command">The refresh token of the login.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A new JWT token, with the same refresh token.</returns>
    /// <response code="401">If the user must log in again.</response>
    [AllowAnonymous]
    [HttpPost(ApiRoutes.Auth.Refresh)]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshSessionCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Makes the refresh token of one phone useless.
    /// </summary>
    /// <param name="command">The refresh token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success, also when it did not work anymore.</returns>
    [AllowAnonymous]
    [HttpPost(ApiRoutes.Auth.Logout)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout([FromBody] LogoutCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }
}

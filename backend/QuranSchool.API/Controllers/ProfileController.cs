using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranSchool.API.Abstractions;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Profile.ChangePassword;
using QuranSchool.Application.Features.Profile.Get;
using QuranSchool.Application.Features.Profile.SetDeletionRequest;
using QuranSchool.Application.Features.Profile.SetPhoto;
using QuranSchool.Application.Features.Profile.Update;

namespace QuranSchool.API.Controllers;

/// <summary>The authenticated user's own details, for every role.</summary>
[Authorize]
[Route(ApiRoutes.Profile.BaseRoute)]
public class ProfileController : ApiController
{
    private readonly ISender _sender;
    private readonly IUserContext _userContext;

    public ProfileController(ISender sender, IUserContext userContext)
    {
        _sender = sender;
        _userContext = userContext;
    }

    /// <summary>
    /// Retrieves the name and contact details of the authenticated user.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The profile.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetProfileQuery(_userContext.UserId), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Replaces the contact details of the authenticated user.
    /// </summary>
    /// <param name="request">The contact details. An empty value removes the detail.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success if the update was performed.</returns>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateProfileCommand(_userContext.UserId, request.Email, request.PhoneNumber, request.Address);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Replaces or removes the photo of the authenticated user. Upload the image first.
    /// </summary>
    /// <param name="request">The ID of the uploaded image, or null to remove the photo.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success if the update was performed.</returns>
    [HttpPut(ApiRoutes.Profile.Photo)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetPhoto([FromBody] SetPhotoRequest request, CancellationToken cancellationToken)
    {
        var command = new SetProfilePhotoCommand(_userContext.UserId, request.FileId);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Changes the password of the authenticated user. All their sessions end, also this one: continue with the new one.
    /// </summary>
    /// <param name="request">The current password, and the new one with at least 6 characters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new session.</returns>
    [HttpPut(ApiRoutes.Profile.Password)]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var command = new ChangePasswordCommand(_userContext.UserId, request.CurrentPassword, request.NewPassword, request.StaySignedIn);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Asks to delete the account of the authenticated student, teacher or parent. An admin has to accept it.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success if the request was saved.</returns>
    [Authorize(Roles = RoleNames.StudentTeacherOrParent)]
    [HttpPost(ApiRoutes.Profile.DeletionRequest)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public Task<IActionResult> RequestDeletion(CancellationToken cancellationToken) =>
        SetDeletionRequestAsync(true, cancellationToken);

    /// <summary>
    /// Takes back the request to delete the account.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success if there is no request anymore.</returns>
    [Authorize(Roles = RoleNames.StudentTeacherOrParent)]
    [HttpDelete(ApiRoutes.Profile.DeletionRequest)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public Task<IActionResult> CancelDeletion(CancellationToken cancellationToken) =>
        SetDeletionRequestAsync(false, cancellationToken);

    private async Task<IActionResult> SetDeletionRequestAsync(bool isRequested, CancellationToken cancellationToken)
    {
        var command = new SetDeletionRequestCommand(_userContext.UserId, isRequested);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }
}

public record ChangePasswordRequest(string CurrentPassword, string NewPassword, bool StaySignedIn = false);

public record SetPhotoRequest(Guid? FileId);

public record UpdateProfileRequest(string? Email, string? PhoneNumber, string? Address);

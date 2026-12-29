using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranSchool.API.Abstractions;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Application.Features.Users.AnswerDeletionRequest;
using QuranSchool.Application.Features.Users.GetDeletionRequests;
using QuranSchool.Application.Features.Users.LinkParent;
using QuranSchool.Application.Features.Users.GetAll;
using QuranSchool.Application.Features.Users.GetById;
using QuranSchool.Application.Features.Users.UnlinkParent;
using QuranSchool.Application.Features.Users.Register;
using QuranSchool.Application.Features.Users.Update;
using QuranSchool.Application.Features.Users.Delete;
using QuranSchool.Domain.Enums;

namespace QuranSchool.API.Controllers;

[Authorize(Roles = RoleNames.Admin)]
[Route(ApiRoutes.Users.BaseRoute)]
public class UsersController : ApiController
{
    private readonly ISender _sender;

    public UsersController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Registers a new user in the system.
    /// </summary>
    /// <param name="command">The user registration details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The ID of the newly created user.</returns>
    /// <response code="200">Returns the unique identifier of the user.</response>
    /// <response code="400">If validation fails or username is taken.</response>
    [HttpPost(ApiRoutes.Users.Register)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterUserCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Retrieves a list of users with pagination and filtering.
    /// </summary>
    /// <param name="role">The role to filter by (optional).</param>
    /// <param name="searchTerm">The term to search for in name or username (optional).</param>
    /// <param name="page">The page number (default 1).</param>
    /// <param name="pageSize">The page size (default 10).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A paged list of users matching the criteria.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(PagedList<UserListItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] UserRole? role, 
        [FromQuery] string? searchTerm, 
        [FromQuery] int page = 1, 
        [FromQuery] int pageSize = 10, 
        CancellationToken cancellationToken = default)
    {
        var query = new GetUsersQuery(role, searchTerm, page, pageSize);
        var result = await _sender.Send(query, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Returns one user with their contact details, classes, parents and children.
    /// </summary>
    [ProducesResponseType(typeof(UserDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [HttpGet("{userId:guid}")]
    public async Task<IActionResult> GetById(Guid userId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetUserByIdQuery(userId), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Updates a user's name, password and contact details. A contact detail that is missing keeps its value.
    /// </summary>
    /// <param name="userId">The ID of the user to update.</param>
    /// <param name="request">The update details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success if the update was performed.</returns>
    [HttpPut("{userId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid userId, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateUserCommand(
            userId, request.FullName, request.Password, request.Email, request.PhoneNumber, request.Address);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Deletes a user from the system.
    /// </summary>
    /// <param name="userId">The ID of the user to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success if the deletion was performed.</returns>
    [HttpDelete("{userId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid userId, CancellationToken cancellationToken)
    {
        var command = new DeleteUserCommand(userId);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Links a student to a parent.
    /// </summary>
    /// <param name="parentId">The ID of the parent.</param>
    /// <param name="studentId">The ID of the student.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>No content if successful.</returns>
    [HttpPost(ApiRoutes.Users.LinkStudent)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LinkStudent(Guid parentId, [FromBody] Guid studentId, CancellationToken cancellationToken)
    {
        var command = new LinkParentCommand(parentId, studentId);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Unlinks a student from a parent. The parent no longer sees the student's data.
    /// </summary>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [HttpDelete(ApiRoutes.Users.UnlinkStudent)]
    public async Task<IActionResult> UnlinkStudent(Guid parentId, Guid studentId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new UnlinkParentCommand(parentId, studentId), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Retrieves the users who asked to delete their account, the oldest request first.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of requests.</returns>
    [HttpGet(ApiRoutes.Users.DeletionRequests)]
    [ProducesResponseType(typeof(List<DeletionRequestResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDeletionRequests(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetDeletionRequestsQuery(), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Accepts a user's request to delete their account, and deletes it.
    /// </summary>
    /// <param name="userId">The ID of the user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success if the account was deleted.</returns>
    [HttpPost(ApiRoutes.Users.AcceptDeletion)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public Task<IActionResult> AcceptDeletion(Guid userId, CancellationToken cancellationToken) =>
        AnswerDeletionRequestAsync(userId, true, cancellationToken);

    /// <summary>
    /// Rejects a user's request to delete their account. The user can ask again.
    /// </summary>
    /// <param name="userId">The ID of the user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success if the request was removed.</returns>
    [HttpPost(ApiRoutes.Users.RejectDeletion)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public Task<IActionResult> RejectDeletion(Guid userId, CancellationToken cancellationToken) =>
        AnswerDeletionRequestAsync(userId, false, cancellationToken);

    private async Task<IActionResult> AnswerDeletionRequestAsync(Guid userId, bool isAccepted, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new AnswerDeletionRequestCommand(userId, isAccepted), cancellationToken);
        return HandleResult(result);
    }
}

public record UpdateUserRequest(
    string FullName,
    string? Password,
    string? Email = null,
    string? PhoneNumber = null,
    string? Address = null);

using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranSchool.API.Abstractions;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Features.Lessons.Create;
using QuranSchool.Application.Features.Lessons.Delete;
using QuranSchool.Application.Features.Lessons.GetAll;
using QuranSchool.Application.Features.Lessons.GetMy;
using QuranSchool.Application.Features.Lessons.Update;

namespace QuranSchool.API.Controllers;

[Authorize]
[Route(ApiRoutes.Lessons.BaseRoute)]
public class LessonsController : ApiController
{
    private readonly ISender _sender;
    private readonly IUserContext _userContext;

    public LessonsController(ISender sender, IUserContext userContext)
    {
        _sender = sender;
        _userContext = userContext;
    }

    /// <summary>
    /// Retrieves the weekly lessons of the authenticated student or teacher, by day and time.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of lessons.</returns>
    [Authorize(Roles = RoleNames.StudentOrTeacher)]
    [HttpGet(ApiRoutes.Lessons.My)]
    [ProducesResponseType(typeof(List<LessonResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyLessons(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetMyLessonsQuery(_userContext.UserId), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Returns the weekly lessons of every class (Admin only).
    /// </summary>
    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    [ProducesResponseType(typeof(List<SchoolLessonResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetAllLessonsQuery(), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Adds a lesson that takes place every week.
    /// </summary>
    /// <param name="command">The lesson details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created lesson ID.</returns>
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create([FromBody] CreateLessonCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Changes a weekly lesson (Admin only).
    /// </summary>
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPut("{lessonId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid lessonId, [FromBody] UpdateLessonRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateLessonCommand(lessonId, request.AllocationId, request.Day, request.StartTime, request.EndTime);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Deletes a lesson.
    /// </summary>
    /// <param name="lessonId">The ID of the lesson to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success if the deletion was performed.</returns>
    [Authorize(Roles = RoleNames.Admin)]
    [HttpDelete("{lessonId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid lessonId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new DeleteLessonCommand(lessonId), cancellationToken);
        return HandleResult(result);
    }
}

public record UpdateLessonRequest(Guid AllocationId, DayOfWeek Day, TimeOnly StartTime, TimeOnly EndTime);

using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranSchool.API.Abstractions;
using QuranSchool.Application.Features.News.Create;
using QuranSchool.Application.Features.News.Delete;
using QuranSchool.Application.Features.News.GetAll;
using QuranSchool.Application.Features.News.Update;

namespace QuranSchool.API.Controllers;

[Authorize]
[Route(ApiRoutes.News.BaseRoute)]
public class NewsController : ApiController
{
    private readonly ISender _sender;

    public NewsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Retrieves the news of the school, the newest first.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of news.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(List<NewsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetAllNewsQuery(), cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Publishes news. Everybody who is logged in can see it and open its image.
    /// </summary>
    /// <param name="command">The news details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created news ID.</returns>
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateNewsCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Changes news (Admin only). Without an image ID, the news has no image.
    /// </summary>
    [Authorize(Roles = RoleNames.Admin)]
    [HttpPut("{newsId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid newsId, [FromBody] UpdateNewsRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateNewsCommand(newsId, request.Title, request.Content, request.ImageId);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Deletes news.
    /// </summary>
    /// <param name="newsId">The ID of the news to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Success if the deletion was performed.</returns>
    [Authorize(Roles = RoleNames.Admin)]
    [HttpDelete("{newsId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid newsId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new DeleteNewsCommand(newsId), cancellationToken);
        return HandleResult(result);
    }
}

public record UpdateNewsRequest(string Title, string Content, Guid? ImageId = null);

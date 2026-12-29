using QuranSchool.Application.Features.Files;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QuranSchool.API.Abstractions;
using QuranSchool.Application.Features.Files.Download;
using QuranSchool.Application.Features.Files.Upload;
using QuranSchool.Application.Features.Submissions;

namespace QuranSchool.API.Controllers;

// One homework can have many files, so these requests have their own, higher limit.
[Authorize]
[EnableRateLimiting("files")]
[Route(ApiRoutes.Files.BaseRoute)]
public class FilesController : ApiController
{
    // Room for the multipart headers around the largest allowed file.
    private const long MaxRequestSize = UploadFileCommandHandler.MaxSizeInBytes + 1024 * 1024;

    private readonly ISender _sender;

    public FilesController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Uploads a PDF, JPG or PNG of at most 10 MB. Send the returned ID with the submission.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The saved file.</returns>
    [HttpPost(ApiRoutes.Files.Upload)]
    [RequestSizeLimit(MaxRequestSize)]
    [ProducesResponseType(typeof(StoredFileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var command = new UploadFileCommand(stream, file.FileName, file.Length);
        var result = await _sender.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>
    /// Downloads a file. News images and photos of teachers are for everybody; other files for their owner, their parents, the teacher it was sent to, and admins.
    /// </summary>
    /// <param name="fileId">The ID of the file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The file.</returns>
    [HttpGet(ApiRoutes.Files.Download)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid fileId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new DownloadFileQuery(fileId), cancellationToken);
        if (result.IsFailure)
        {
            return HandleResult(result);
        }

        Response.Headers.XContentTypeOptions = "nosniff";
        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }
}

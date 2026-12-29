using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.News.Update;

public sealed class UpdateNewsCommandHandler : IRequestHandler<UpdateNewsCommand, Result>
{
    private readonly INewsRepository _newsRepository;
    private readonly IStoredFileRepository _fileRepository;

    public UpdateNewsCommandHandler(INewsRepository newsRepository, IStoredFileRepository fileRepository)
    {
        _newsRepository = newsRepository;
        _fileRepository = fileRepository;
    }

    public async Task<Result> Handle(UpdateNewsCommand request, CancellationToken cancellationToken)
    {
        var news = await _newsRepository.GetByIdAsync(request.NewsId, cancellationToken);
        if (news is null)
        {
            return Result.Failure(DomainErrors.News.NotFound);
        }

        if (request.ImageId is { } imageId && imageId != news.ImageId)
        {
            var image = await _fileRepository.GetByIdAsync(imageId, cancellationToken);

            // Everybody can open news images, so homework files are refused.
            if (image is null || image.SubmissionId is not null || !image.ContentType.StartsWith("image/"))
            {
                return Result.Failure(DomainErrors.News.InvalidImage);
            }
        }

        var result = news.Update(request.Title, request.Content, request.ImageId);
        if (result.IsFailure)
        {
            return result;
        }

        await _newsRepository.UpdateAsync(news, cancellationToken);

        return Result.Success();
    }
}

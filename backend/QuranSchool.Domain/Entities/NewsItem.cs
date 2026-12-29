using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Domain.Entities;

public class NewsItem : Entity
{
    private NewsItem(string title, string content, Guid? imageId)
    {
        Title = title;
        Content = content;
        ImageId = imageId;
    }

    private NewsItem()
    {
    }

    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public Guid? ImageId { get; private set; }

    public StoredFile? Image { get; set; }

    public static Result<NewsItem> Create(string title, string content, Guid? imageId = null)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<NewsItem>.Failure(DomainErrors.News.EmptyTitle);
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            return Result<NewsItem>.Failure(DomainErrors.News.EmptyContent);
        }

        return new NewsItem(title, content, imageId);
    }

    public Result Update(string title, string content, Guid? imageId)
    {
        var result = Create(title, content, imageId);
        if (result.IsFailure)
        {
            return Result.Failure(result.Error);
        }

        Title = title;
        Content = content;
        ImageId = imageId;
        return Result.Success();
    }
}

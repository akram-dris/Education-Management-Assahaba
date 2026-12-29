using MediatR;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.News.Update;

/// <param name="ImageId">An image that was uploaded before, or null to have no image.</param>
public record UpdateNewsCommand(Guid NewsId, string Title, string Content, Guid? ImageId) : IRequest<Result>;

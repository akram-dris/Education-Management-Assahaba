using MediatR;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Users.UnlinkParent;

public record UnlinkParentCommand(Guid ParentId, Guid StudentId) : IRequest<Result>;

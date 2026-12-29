using MediatR;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Users.GetDeletionRequests;

public record DeletionRequestResponse(Guid UserId, string Username, string FullName, DateTime RequestedAt, string Role);

public record GetDeletionRequestsQuery : IRequest<Result<List<DeletionRequestResponse>>>;

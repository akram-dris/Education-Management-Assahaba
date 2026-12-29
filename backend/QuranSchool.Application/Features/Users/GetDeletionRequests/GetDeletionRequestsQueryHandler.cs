using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Users.GetDeletionRequests;

public sealed class GetDeletionRequestsQueryHandler
    : IRequestHandler<GetDeletionRequestsQuery, Result<List<DeletionRequestResponse>>>
{
    private readonly IUserRepository _userRepository;

    public GetDeletionRequestsQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<List<DeletionRequestResponse>>> Handle(
        GetDeletionRequestsQuery request,
        CancellationToken cancellationToken)
    {
        var users = await _userRepository.GetWithDeletionRequestAsync(cancellationToken);

        return users
            .Select(u => new DeletionRequestResponse(u.Id, u.Username, u.FullName, u.DeletionRequestedAt!.Value, u.Role.ToString()))
            .ToList();
    }
}

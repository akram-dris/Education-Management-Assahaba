using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Users.GetAll;

public sealed class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, Result<PagedList<UserListItemResponse>>>
{
    private readonly IUserRepository _userRepository;
    private readonly IAdminReadRepository _adminRepository;

    public GetUsersQueryHandler(IUserRepository userRepository, IAdminReadRepository adminRepository)
    {
        _userRepository = userRepository;
        _adminRepository = adminRepository;
    }

    public async Task<Result<PagedList<UserListItemResponse>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var pagedUsers = await _userRepository.GetPagedAsync(
            request.SearchTerm,
            request.Role,
            request.Page,
            request.PageSize,
            cancellationToken);

        var items = await _adminRepository.GetUserListItemsAsync(pagedUsers.Items, cancellationToken);

        return new PagedList<UserListItemResponse>(
            items,
            pagedUsers.Page,
            pagedUsers.PageSize,
            pagedUsers.TotalCount);
    }
}

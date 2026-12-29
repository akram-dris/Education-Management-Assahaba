using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Users.GetById;

public sealed class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, Result<UserDetailsResponse>>
{
    private readonly IAdminReadRepository _adminRepository;
    private readonly IAgreementRepository _agreements;

    public GetUserByIdQueryHandler(IAdminReadRepository adminRepository, IAgreementRepository agreements)
    {
        _adminRepository = adminRepository;
        _agreements = agreements;
    }

    public async Task<Result<UserDetailsResponse>> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await _adminRepository.GetUserDetailsAsync(request.UserId, cancellationToken);
        return user is null
            ? Result<UserDetailsResponse>.Failure(DomainErrors.User.NotFound)
            : user with { Agreements = await _agreements.GetHistoryAsync(user.Id, cancellationToken) };
    }
}

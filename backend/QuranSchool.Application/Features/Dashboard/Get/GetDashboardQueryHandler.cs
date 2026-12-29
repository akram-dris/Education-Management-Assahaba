using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Dashboard.Get;

public sealed class GetDashboardQueryHandler : IRequestHandler<GetDashboardQuery, Result<DashboardResponse>>
{
    private readonly IAdminReadRepository _adminRepository;

    public GetDashboardQueryHandler(IAdminReadRepository adminRepository)
    {
        _adminRepository = adminRepository;
    }

    public async Task<Result<DashboardResponse>> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
    {
        return await _adminRepository.GetDashboardAsync(cancellationToken);
    }
}

using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Enrollments.GetAll;

public sealed class GetAllEnrollmentsQueryHandler : IRequestHandler<GetAllEnrollmentsQuery, Result<List<EnrollmentResponse>>>
{
    private readonly IAdminReadRepository _adminRepository;

    public GetAllEnrollmentsQueryHandler(IAdminReadRepository adminRepository)
    {
        _adminRepository = adminRepository;
    }

    public async Task<Result<List<EnrollmentResponse>>> Handle(GetAllEnrollmentsQuery request, CancellationToken cancellationToken)
    {
        return await _adminRepository.GetEnrollmentsAsync(cancellationToken);
    }
}

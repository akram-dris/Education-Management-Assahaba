using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Lessons.GetAll;

public sealed class GetAllLessonsQueryHandler : IRequestHandler<GetAllLessonsQuery, Result<List<SchoolLessonResponse>>>
{
    private readonly IAdminReadRepository _adminRepository;

    public GetAllLessonsQueryHandler(IAdminReadRepository adminRepository)
    {
        _adminRepository = adminRepository;
    }

    public async Task<Result<List<SchoolLessonResponse>>> Handle(GetAllLessonsQuery request, CancellationToken cancellationToken)
    {
        return await _adminRepository.GetLessonsAsync(cancellationToken);
    }
}

using QuranSchool.Application.Features.Activity.Get;
using QuranSchool.Application.Features.Dashboard.Get;
using QuranSchool.Application.Features.Enrollments.GetAll;
using QuranSchool.Application.Features.Lessons.GetAll;
using QuranSchool.Application.Features.Users.GetAll;
using QuranSchool.Application.Features.Users.GetById;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;

namespace QuranSchool.Application.Abstractions.Persistence;

/// <summary>What only admins can read: data of the whole school.</summary>
public interface IAdminReadRepository
{
    /// <summary>Adds the classes, subjects and children to these users, in the same order.</summary>
    Task<List<UserListItemResponse>> GetUserListItemsAsync(IReadOnlyCollection<User> users, CancellationToken cancellationToken = default);
    Task<UserDetailsResponse?> GetUserDetailsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<EnrollmentResponse>> GetEnrollmentsAsync(CancellationToken cancellationToken = default);
    Task<List<SchoolLessonResponse>> GetLessonsAsync(CancellationToken cancellationToken = default);
    Task<DashboardResponse> GetDashboardAsync(CancellationToken cancellationToken = default);
    Task<PagedList<ActivityResponse>> GetActivityAsync(int page, int pageSize, CancellationToken cancellationToken = default);
}

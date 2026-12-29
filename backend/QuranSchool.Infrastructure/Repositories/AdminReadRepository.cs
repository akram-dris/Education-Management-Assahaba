using Microsoft.EntityFrameworkCore;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Features.Activity.Get;
using QuranSchool.Application.Features.Dashboard.Get;
using QuranSchool.Application.Features.Enrollments.GetAll;
using QuranSchool.Application.Features.Lessons.GetAll;
using QuranSchool.Application.Features.Users.GetAll;
using QuranSchool.Application.Features.Users.GetById;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;

namespace QuranSchool.Infrastructure.Repositories;

public class AdminReadRepository : IAdminReadRepository
{
    private readonly ApplicationDbContext _dbContext;

    public AdminReadRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedList<ActivityResponse>> GetActivityAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var totalCount = await _dbContext.Activity.CountAsync(cancellationToken);
        var entries = await _dbContext.Activity.AsNoTracking()
            .OrderByDescending(e => e.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        var items = entries
            .Select(e => new ActivityResponse(
                e.Id, e.At, e.AdminName, e.Action.ToString(), e.Kind, e.ItemId, e.Name,
                e.Fields.Split(',', StringSplitOptions.RemoveEmptyEntries)))
            .ToList();
        return new PagedList<ActivityResponse>(items, page, pageSize, totalCount);
    }

    public async Task<List<UserListItemResponse>> GetUserListItemsAsync(IReadOnlyCollection<User> users, CancellationToken cancellationToken = default)
    {
        var ids = users.Select(u => u.Id).ToList();

        var classes = await _dbContext.Enrollments
            .Where(e => ids.Contains(e.StudentId))
            .Select(e => new { UserId = e.StudentId, e.Class!.Name })
            .ToListAsync(cancellationToken);
        var subjects = await _dbContext.Allocations
            .Where(a => ids.Contains(a.TeacherId) && !a.Class!.IsDeleted)
            .Select(a => new { UserId = a.TeacherId, a.Subject!.Name })
            .Distinct()
            .ToListAsync(cancellationToken);
        var children = await _dbContext.ParentStudents
            .Where(ps => ids.Contains(ps.ParentId) && !ps.Student!.IsDeleted)
            .Select(ps => ps.ParentId)
            .ToListAsync(cancellationToken);

        return users.Select(u => new UserListItemResponse(
            u.Id,
            u.Username,
            u.FullName,
            u.Role.ToString(),
            classes.Where(c => c.UserId == u.Id).Select(c => c.Name).Order().ToList(),
            subjects.Where(s => s.UserId == u.Id).Select(s => s.Name).Order().ToList(),
            children.Count(parentId => parentId == u.Id))).ToList();
    }

    public async Task<UserDetailsResponse?> GetUserDetailsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var classes = await _dbContext.Enrollments
            .Where(e => e.StudentId == userId)
            .OrderBy(e => e.Class!.Name)
            .Select(e => new UserClassResponse(
                e.Id,
                e.ClassId,
                e.Class!.Name,
                _dbContext.Allocations
                    .Where(a => a.ClassId == e.ClassId && !a.Teacher!.IsDeleted)
                    .Select(a => a.Subject!.Name)
                    .Distinct()
                    .OrderBy(name => name)
                    .ToList()))
            .ToListAsync(cancellationToken);

        var groups = await _dbContext.Allocations
            .Where(a => a.TeacherId == userId)
            .OrderBy(a => a.Class!.Name)
            .ThenBy(a => a.Subject!.Name)
            .Select(a => new UserGroupResponse(a.Id, a.ClassId, a.Class!.Name, a.Subject!.Name))
            .ToListAsync(cancellationToken);

        var parents = await _dbContext.ParentStudents
            .Where(ps => ps.StudentId == userId)
            .OrderBy(ps => ps.Parent!.FullName)
            .Select(ps => new PersonResponse(ps.ParentId, ps.Parent!.Username, ps.Parent.FullName))
            .ToListAsync(cancellationToken);

        var children = await _dbContext.ParentStudents
            .Where(ps => ps.ParentId == userId)
            .OrderBy(ps => ps.Student!.FullName)
            .Select(ps => new ChildResponse(
                ps.StudentId,
                ps.Student!.Username,
                ps.Student.FullName,
                _dbContext.Enrollments
                    .Where(e => e.StudentId == ps.StudentId)
                    .OrderBy(e => e.Class!.Name)
                    .Select(e => e.Class!.Name)
                    .ToList()))
            .ToListAsync(cancellationToken);

        return new UserDetailsResponse(
            user.Id,
            user.Username,
            user.FullName,
            user.Role.ToString(),
            user.Email,
            user.PhoneNumber,
            user.Address,
            user.PhotoId,
            classes,
            groups,
            parents,
            children,
            []);
    }

    public async Task<List<EnrollmentResponse>> GetEnrollmentsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Enrollments
            .Where(e => !e.Class!.IsDeleted)
            .OrderBy(e => e.Student!.FullName)
            .Select(e => new EnrollmentResponse(e.Id, e.ClassId, e.StudentId, e.Student!.Username, e.Student.FullName))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<SchoolLessonResponse>> GetLessonsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Lessons
            .OrderBy(l => l.Day)
            .ThenBy(l => l.StartTime)
            .ThenBy(l => l.Allocation!.Class!.Name)
            .Select(l => new SchoolLessonResponse(
                l.Id,
                l.AllocationId,
                l.Day,
                l.StartTime,
                l.EndTime,
                l.Allocation!.ClassId,
                l.Allocation.Class!.Name,
                l.Allocation.Subject!.Name,
                l.Allocation.Teacher!.FullName))
            .ToListAsync(cancellationToken);
    }

    public async Task<DashboardResponse> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _dbContext.Users
            .GroupBy(u => u.Role)
            .Select(group => new { Role = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Role, group => group.Count, cancellationToken);

        var studentsWithoutClass = await _dbContext.Users
            .Where(u => u.Role == UserRole.Student &&
                !_dbContext.Enrollments.Any(e => e.StudentId == u.Id && !e.Class!.IsDeleted))
            .OrderBy(u => u.FullName)
            .Select(u => new PersonResponse(u.Id, u.Username, u.FullName))
            .ToListAsync(cancellationToken);

        var parentsWithoutChildren = await _dbContext.Users
            .Where(u => u.Role == UserRole.Parent &&
                !_dbContext.ParentStudents.Any(ps => ps.ParentId == u.Id && !ps.Student!.IsDeleted))
            .OrderBy(u => u.FullName)
            .Select(u => new PersonResponse(u.Id, u.Username, u.FullName))
            .ToListAsync(cancellationToken);

        // Compared with the teachers who still have an account, because deleted ones are filtered out.
        var groupsWithoutTeacher = await _dbContext.Allocations
            .Where(a => !_dbContext.Users.Any(u => u.Id == a.TeacherId) &&
                !_dbContext.Allocations.Any(other => other.ClassId == a.ClassId && other.SubjectId == a.SubjectId &&
                    _dbContext.Users.Any(u => u.Id == other.TeacherId)))
            .OrderBy(a => a.Class!.Name)
            .ThenBy(a => a.Subject!.Name)
            .Select(a => new GroupWithoutTeacherResponse(a.Id, a.ClassId, a.Class!.Name, a.SubjectId, a.Subject!.Name))
            .ToListAsync(cancellationToken);

        // Students who cannot log in, because the newest decision is not an agreement.
        var blockedStudents = await _dbContext.ChildAgreements
            .CountAsync(a => _dbContext.Users.Any(u => u.Id == a.StudentId) &&
                _dbContext.AgreementDecisions
                    .Where(d => d.AgreementId == a.Id)
                    .OrderByDescending(d => d.Id)
                    .Select(d => d.Answer)
                    .First() != AgreementAnswer.Agreed, cancellationToken);

        return new DashboardResponse(
            roles.GetValueOrDefault(UserRole.Student),
            roles.GetValueOrDefault(UserRole.Teacher),
            roles.GetValueOrDefault(UserRole.Parent),
            roles.GetValueOrDefault(UserRole.Admin),
            await _dbContext.Classes.CountAsync(cancellationToken),
            await _dbContext.Subjects.CountAsync(cancellationToken),
            await _dbContext.Lessons.CountAsync(l => !l.Allocation!.Class!.IsDeleted &&
                !l.Allocation.Subject!.IsDeleted && !l.Allocation.Teacher!.IsDeleted, cancellationToken),
            await _dbContext.Users.CountAsync(u => u.DeletionRequestedAt != null, cancellationToken),
            blockedStudents,
            studentsWithoutClass,
            parentsWithoutChildren,
            groupsWithoutTeacher);
    }
}

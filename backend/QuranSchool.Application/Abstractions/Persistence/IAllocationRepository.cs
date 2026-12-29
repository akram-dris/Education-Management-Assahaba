using QuranSchool.Application.Features.Allocations.GetMy;
using QuranSchool.Domain.Entities;

namespace QuranSchool.Application.Abstractions.Persistence;

public interface IAllocationRepository
{
    Task<Allocation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>Also finds an allocation whose teacher was deleted, so it can get another teacher.</summary>
    Task<Allocation?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Allocation>> GetAllAsync(CancellationToken cancellationToken = default);
    /// <summary>The teacher's groups with their students, by class and subject name.</summary>
    Task<List<TeacherGroupResponse>> GetGroupsOfTeacherAsync(Guid teacherId, CancellationToken cancellationToken = default);

    /// <summary>Whether the student is in one of the teacher's classes.</summary>
    Task<bool> IsStudentOfTeacherAsync(Guid studentId, Guid teacherId, CancellationToken cancellationToken = default);

    Task<List<Allocation>> GetByTeacherIdAsync(Guid teacherId, CancellationToken cancellationToken = default);
    Task AddAsync(Allocation allocation, CancellationToken cancellationToken = default);
    Task UpdateAsync(Allocation allocation, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid teacherId, Guid classId, Guid subjectId, CancellationToken cancellationToken = default);
    Task DeleteAsync(Allocation allocation, CancellationToken cancellationToken = default);
}

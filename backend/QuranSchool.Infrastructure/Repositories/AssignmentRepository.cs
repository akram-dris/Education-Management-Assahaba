using QuranSchool.Application.Features.Files;
using Microsoft.EntityFrameworkCore;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Features.Assignments.GetMy;
using QuranSchool.Application.Features.Assignments.GetTeaching;
using QuranSchool.Application.Features.Submissions;
using QuranSchool.Domain.Entities;
using QuranSchool.Infrastructure.Persistence;

namespace QuranSchool.Infrastructure.Repositories;

public class AssignmentRepository : IAssignmentRepository
{
    private readonly ApplicationDbContext _dbContext;

    public AssignmentRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Assignment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Assignments
            .Include(a => a.Allocation)
            .Include(a => a.Files)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<List<AssignmentResponse>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        // Deleted rows are filtered by hand here. The automatic filter would also hide
        // assignments whose teacher or subject was deleted.
        return await _dbContext.Assignments
            .IgnoreQueryFilters()
            .Where(a => !a.IsDeleted && !a.Allocation!.IsDeleted)
            // A new student does not get the homework from before they joined the class. Homework they
            // already answered stays, for a student who left the class and came back.
            .Where(a => _dbContext.Enrollments.Any(e =>
                !e.IsDeleted && e.StudentId == studentId && e.ClassId == a.Allocation!.ClassId &&
                (e.CreatedAt <= a.CreatedAt || _dbContext.Submissions.Any(s =>
                    !s.IsDeleted && s.AssignmentId == a.Id && s.StudentId == studentId))))
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AssignmentResponse(
                a.Id,
                a.AllocationId,
                a.Title,
                a.Description,
                a.DueDate,
                a.CreatedAt,
                a.Allocation!.Subject!.Name,
                a.Allocation.Class!.Name,
                a.Allocation.Teacher!.FullName,
                _dbContext.Submissions
                    .Where(s => !s.IsDeleted && s.AssignmentId == a.Id && s.StudentId == studentId)
                    .Select(s => new SubmissionResponse(
                        s.Id,
                        s.AnswerTitle,
                        s.AnswerText,
                        s.AnswerFormat,
                        s.Files
                            .Where(f => !f.IsDeleted)
                            .OrderBy(f => f.CreatedAt)
                            .Select(f => new StoredFileResponse(f.Id, f.FileName, f.ContentType, f.SizeInBytes))
                            .ToList(),
                        s.Grade,
                        s.Remarks,
                        s.CreatedAt))
                    .FirstOrDefault(),
                a.Allocation.Teacher.PhotoId,
                a.DescriptionFormat,
                a.Files
                    .Where(f => !f.IsDeleted)
                    .OrderBy(f => f.CreatedAt)
                    .Select(f => new StoredFileResponse(f.Id, f.FileName, f.ContentType, f.SizeInBytes))
                    .ToList()))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<TeachingAssignmentResponse>> GetForTeacherAsync(Guid teacherId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Assignments
            .Where(a => a.Allocation!.TeacherId == teacherId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new TeachingAssignmentResponse(
                a.Id,
                a.AllocationId,
                a.Allocation!.Class!.Name,
                a.Allocation.Subject!.Name,
                a.Title,
                a.Description,
                a.DescriptionFormat,
                a.DueDate,
                a.CreatedAt,
                a.Files
                    .Where(f => !f.IsDeleted)
                    .OrderBy(f => f.CreatedAt)
                    .Select(f => new StoredFileResponse(f.Id, f.FileName, f.ContentType, f.SizeInBytes))
                    .ToList()))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Assignment>> GetByClassIdAsync(Guid classId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Assignments
            .Where(a => _dbContext.Allocations.Any(al => al.Id == a.AllocationId && al.ClassId == classId))
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Assignment>> GetByAllocationIdAsync(Guid allocationId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Assignments
            .Where(a => a.AllocationId == allocationId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Assignment assignment, CancellationToken cancellationToken = default)
    {
        await _dbContext.Assignments.AddAsync(assignment, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Assignment assignment, CancellationToken cancellationToken = default)
    {
        _dbContext.Assignments.Update(assignment);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Assignment assignment, CancellationToken cancellationToken = default)
    {
        _dbContext.Assignments.Remove(assignment);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

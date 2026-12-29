using Microsoft.EntityFrameworkCore;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Entities;
using QuranSchool.Infrastructure.Persistence;

namespace QuranSchool.Infrastructure.Repositories;

public class StoredFileRepository : IStoredFileRepository
{
    private readonly ApplicationDbContext _dbContext;

    public StoredFileRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StoredFile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.StoredFiles.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
    }

    public async Task<List<StoredFile>> GetUnusedAsync(List<Guid> ids, Guid ownerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.StoredFiles
            .Where(f => ids.Contains(f.Id) && f.OwnerId == ownerId && f.SubmissionId == null && f.AssignmentId == null)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsSubmittedToTeacherAsync(Guid id, Guid teacherId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Submissions.AnyAsync(
            s => s.Files.Any(f => f.Id == id) && s.Assignment!.Allocation!.TeacherId == teacherId,
            cancellationToken);
    }

    public async Task<bool> IsAssignmentFileOfUserAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Assignments.AnyAsync(
            a => a.Files.Any(f => f.Id == id) && (
                a.Allocation!.TeacherId == userId ||
                _dbContext.Enrollments.Any(e => e.ClassId == a.Allocation.ClassId && (
                    e.StudentId == userId ||
                    _dbContext.ParentStudents.Any(p => p.ParentId == userId && p.StudentId == e.StudentId)))),
            cancellationToken);
    }

    public async Task<long> GetTotalSizeAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        // The files of deleted homework are still on the disk.
        return await _dbContext.StoredFiles
            .IgnoreQueryFilters()
            .Where(f => f.OwnerId == ownerId)
            .SumAsync(f => f.SizeInBytes, cancellationToken);
    }

    public async Task AddAsync(StoredFile file, CancellationToken cancellationToken = default)
    {
        await _dbContext.StoredFiles.AddAsync(file, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

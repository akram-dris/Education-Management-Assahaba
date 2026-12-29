using Microsoft.EntityFrameworkCore;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Features.Lessons.GetMy;
using QuranSchool.Domain.Entities;
using QuranSchool.Infrastructure.Persistence;

namespace QuranSchool.Infrastructure.Repositories;

public class LessonRepository : ILessonRepository
{
    private readonly ApplicationDbContext _dbContext;

    public LessonRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Lesson?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Lessons.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
    }

    public async Task<List<LessonResponse>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Lessons
            .Where(l => l.Allocation!.TeacherId == userId || _dbContext.Enrollments.Any(e =>
                e.StudentId == userId && e.ClassId == l.Allocation!.ClassId))
            .OrderBy(l => l.Day)
            .ThenBy(l => l.StartTime)
            .Select(l => new LessonResponse(
                l.Id,
                l.Day,
                l.StartTime,
                l.EndTime,
                l.Allocation!.Class!.Name,
                l.Allocation.Subject!.Name,
                l.Allocation.Teacher!.FullName,
                l.Allocation.Teacher.PhotoId))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Lesson lesson, CancellationToken cancellationToken = default)
    {
        await _dbContext.Lessons.AddAsync(lesson, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Lesson lesson, CancellationToken cancellationToken = default)
    {
        _dbContext.Lessons.Update(lesson);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Lesson lesson, CancellationToken cancellationToken = default)
    {
        _dbContext.Lessons.Remove(lesson);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

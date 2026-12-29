using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using QuranSchool.Application.Abstractions.Storage;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;

namespace QuranSchool.Infrastructure.Erasure;

/// <summary>
/// Removes everything about the students who left, as parents were promised. Only students: the homework that a teacher
/// gave belongs to the classes, and a parent's account is not part of that promise.
/// </summary>
public class StudentEraser(ApplicationDbContext context, IFileStorage storage, ILogger<StudentEraser> logger)
{
    /// <summary>The app tells parents this number: see agreement_text_card.dart of its project.</summary>
    public static readonly TimeSpan KeptFor = TimeSpan.FromDays(30);

    /// <summary>Returns how many students were erased. One that fails is tried again the next time.</summary>
    public async Task<int> EraseAsync(CancellationToken cancellationToken = default)
    {
        var limit = DateTime.UtcNow - KeptFor;
        var studentIds = await context.Users.IgnoreQueryFilters()
            .Where(u => u.Role == UserRole.Student && u.IsDeleted && u.DeletedAt <= limit)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        var erased = 0;
        foreach (var studentId in studentIds)
        {
            try
            {
                await EraseAsync(studentId, cancellationToken);
                erased++;
                logger.LogInformation("Erased the student {StudentId}", studentId);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Could not erase the student {StudentId}", studentId);
            }
        }

        return erased;
    }

    private async Task EraseAsync(Guid studentId, CancellationToken cancellationToken)
    {
        // Without the filters, because hidden rows have to go too.
        var answers = context.Submissions.IgnoreQueryFilters().Where(s => s.StudentId == studentId);
        var files = context.StoredFiles.IgnoreQueryFilters()
            .Where(f => f.OwnerId == studentId || answers.Any(a => a.Id == f.SubmissionId));

        // Before the rows, which have the names: a file that is left behind could not be found again.
        foreach (var storageName in await files.Select(f => f.StorageName).ToListAsync(cancellationToken))
        {
            storage.DeleteFile(storageName);
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await files.ExecuteDeleteAsync(cancellationToken);
        await answers.ExecuteDeleteAsync(cancellationToken);
        await context.AttendanceRecords.IgnoreQueryFilters().Where(r => r.StudentId == studentId).ExecuteDeleteAsync(cancellationToken);
        await context.Enrollments.IgnoreQueryFilters().Where(e => e.StudentId == studentId).ExecuteDeleteAsync(cancellationToken);
        await context.ParentStudents.IgnoreQueryFilters().Where(l => l.StudentId == studentId).ExecuteDeleteAsync(cancellationToken);
        await context.RefreshTokens.Where(t => t.UserId == studentId).ExecuteDeleteAsync(cancellationToken);

        // What the admins and the parents did stays, without the child.
        await context.Activity.Where(e => e.StudentId == studentId).ExecuteUpdateAsync(
            e => e.SetProperty(x => x.Name, string.Empty)
                .SetProperty(x => x.ItemId, Guid.Empty)
                .SetProperty(x => x.StudentId, (Guid?)null),
            cancellationToken);
        await context.ChildAgreements.Where(a => a.StudentId == studentId).ExecuteUpdateAsync(
            a => a.SetProperty(x => x.StudentId, (Guid?)null).SetProperty(x => x.ChildName, (string?)null),
            cancellationToken);

        await context.Users.IgnoreQueryFilters().Where(u => u.Id == studentId).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

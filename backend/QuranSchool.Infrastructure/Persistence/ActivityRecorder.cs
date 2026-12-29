using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;

namespace QuranSchool.Infrastructure.Persistence;

/// <summary>Describes the changes of an admin for the activity log.</summary>
internal sealed class ActivityRecorder(ApplicationDbContext context)
{
    /// <summary>Fields that say nothing to a person, or that change by themselves.</summary>
    private static readonly HashSet<string> HiddenFields =
    [
        nameof(Entity.CreatedAt), nameof(Entity.CreatedBy), nameof(Entity.LastModifiedAt), nameof(Entity.LastModifiedBy),
        nameof(Entity.IsDeleted), nameof(User.SessionVersion), nameof(Assignment.DescriptionFormat), nameof(Submission.AnswerFormat)
    ];

    public async Task<List<ActivityEntry>> DescribeAsync(
        IReadOnlyCollection<EntityEntry<Entity>> changes, Guid adminId, CancellationToken cancellationToken)
    {
        var entries = new List<ActivityEntry>();
        foreach (var change in changes)
        {
            var (action, fields) = Read(change);
            // Saving a form without a change is not an activity.
            if (action == ActivityAction.Changed && fields.Count == 0)
            {
                continue;
            }

            if (await DescribeAsync(change.Entity, action, fields, adminId, cancellationToken) is { } entry)
            {
                entries.Add(entry);
            }
        }

        return entries;
    }

    public async Task<ActivityEntry?> DescribeAsync(
        Entity item, ActivityAction action, List<string> fields, Guid adminId, CancellationToken cancellationToken)
    {
        if (await NameAsync(item, cancellationToken) is not var (kind, name))
        {
            return null;
        }

        var adminName = await All<User>().Where(u => u.Id == adminId).Select(u => u.FullName).FirstOrDefaultAsync(cancellationToken);
        return new ActivityEntry(
            adminId, adminName ?? string.Empty, action, kind, item.Id, name, string.Join(',', fields), StudentOf(item));
    }

    /// <summary>The student whose name <see cref="NameAsync"/> gives.</summary>
    private static Guid? StudentOf(Entity item) => item switch
    {
        User { Role: UserRole.Student } student => student.Id,
        Enrollment enrollment => enrollment.StudentId,
        ParentStudent link => link.StudentId,
        Submission answer => answer.StudentId,
        _ => null
    };

    private static (ActivityAction Action, List<string> Fields) Read(EntityEntry<Entity> change)
    {
        if (change.State == EntityState.Added)
        {
            return (ActivityAction.Added, []);
        }

        var wasDeleted = change.OriginalValues.GetValue<bool>(nameof(Entity.IsDeleted));
        if (change.State == EntityState.Deleted || (change.Entity.IsDeleted && !wasDeleted))
        {
            return (ActivityAction.Deleted, []);
        }

        // The repositories mark every field as modified, so the values are compared.
        var fields = change.Properties
            .Where(p => !HiddenFields.Contains(p.Metadata.Name) && !Equals(p.OriginalValue, p.CurrentValue))
            .Select(p => p.Metadata.Name == nameof(User.PasswordHash) ? "Password" : p.Metadata.Name)
            .Order(StringComparer.Ordinal)
            .ToList();
        return (ActivityAction.Changed, fields);
    }

    private async Task<(string Kind, string Name)?> NameAsync(Entity item, CancellationToken cancellationToken) => item switch
    {
        User user => ("Person", user.FullName),
        Class schoolClass => ("Class", schoolClass.Name),
        Subject subject => ("Subject", subject.Name),
        NewsItem news => ("News", news.Title),
        Allocation group => ("Group", Join(await GroupAsync(group, cancellationToken), await PersonAsync(group.TeacherId, cancellationToken))),
        Lesson lesson => ("Lesson", await GroupAsync(lesson.AllocationId, cancellationToken)),
        Enrollment enrollment => ("Enrollment", Join(
            await PersonAsync(enrollment.StudentId, cancellationToken), await ClassAsync(enrollment.ClassId, cancellationToken))),
        ParentStudent link => ("ParentLink", Join(
            await PersonAsync(link.ParentId, cancellationToken), await PersonAsync(link.StudentId, cancellationToken))),
        Assignment homework => ("Homework", Join(homework.Title, await GroupAsync(homework.AllocationId, cancellationToken))),
        Submission answer => ("Answer", Join(
            await PersonAsync(answer.StudentId, cancellationToken),
            await All<Assignment>().Where(a => a.Id == answer.AssignmentId).Select(a => a.Title).FirstOrDefaultAsync(cancellationToken))),
        AttendanceSession session => ("Attendance", Join(
            await GroupAsync(session.AllocationId, cancellationToken), session.SessionDate.ToString("yyyy-MM-dd"))),
        // Files belong to one of the others, and only teachers fill in attendance.
        _ => null
    };

    private static string Join(params string?[] names) => string.Join(" · ", names.Where(n => !string.IsNullOrEmpty(n)));

    /// <summary>Deleted ones too: a class without its teacher still has a name.</summary>
    private IQueryable<T> All<T>() where T : Entity => context.Set<T>().IgnoreQueryFilters().AsNoTracking();

    private Task<string?> PersonAsync(Guid id, CancellationToken cancellationToken) =>
        All<User>().Where(u => u.Id == id).Select(u => u.FullName).FirstOrDefaultAsync(cancellationToken);

    private Task<string?> ClassAsync(Guid id, CancellationToken cancellationToken) =>
        All<Class>().Where(c => c.Id == id).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken);

    private async Task<string> GroupAsync(Allocation group, CancellationToken cancellationToken) => Join(
        await All<Subject>().Where(s => s.Id == group.SubjectId).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken),
        await ClassAsync(group.ClassId, cancellationToken));

    private async Task<string> GroupAsync(Guid id, CancellationToken cancellationToken) =>
        await All<Allocation>().FirstOrDefaultAsync(a => a.Id == id, cancellationToken) is { } group
            ? await GroupAsync(group, cancellationToken)
            : string.Empty;
}

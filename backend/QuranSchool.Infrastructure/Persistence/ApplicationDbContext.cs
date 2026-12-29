using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Query;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;

namespace QuranSchool.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    /// <summary>The log has the names of people, so it is not kept forever.</summary>
    private static readonly TimeSpan ActivityLifetime = TimeSpan.FromDays(365);

    private readonly IUserContext? _userContext;
    private readonly ActivityRecorder _activity;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        IUserContext? userContext = null) : base(options)
    {
        _userContext = userContext;
        _activity = new ActivityRecorder(this);
    }

    public DbSet<User> Users { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<Class> Classes { get; set; }
    public DbSet<Subject> Subjects { get; set; }
    public DbSet<Allocation> Allocations { get; set; }
    public DbSet<Enrollment> Enrollments { get; set; }
    public DbSet<ParentStudent> ParentStudents { get; set; }
    public DbSet<Assignment> Assignments { get; set; }
    public DbSet<Submission> Submissions { get; set; }
    public DbSet<StoredFile> StoredFiles { get; set; }
    public DbSet<Lesson> Lessons { get; set; }
    public DbSet<NewsItem> News { get; set; }
    public DbSet<AttendanceSession> AttendanceSessions { get; set; }
    public DbSet<AttendanceRecord> AttendanceRecords { get; set; }
    public DbSet<ActivityEntry> Activity { get; set; }
    public DbSet<ChildAgreement> ChildAgreements { get; set; }
    public DbSet<AgreementDecision> AgreementDecisions { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
    }

    /// <summary>For an item that is deleted without <see cref="SaveChangesAsync"/>. Call it in the same transaction.</summary>
    public async Task RecordDeletedAsync(Entity item, CancellationToken cancellationToken)
    {
        if (_userContext is { IsAdmin: true } admin &&
            await _activity.DescribeAsync(item, ActivityAction.Deleted, [], admin.UserId, cancellationToken) is { } entry)
        {
            Activity.Add(entry);
            await base.SaveChangesAsync(cancellationToken);
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker
            .Entries<Entity>()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified || e.State == EntityState.Deleted)
            .ToList();

        // Saved together with the change itself, so there is never one without the other.
        if (_userContext is { IsAdmin: true } admin && entries.Count > 0)
        {
            Activity.AddRange(await _activity.DescribeAsync(entries, admin.UserId, cancellationToken));
            var oldest = DateTime.UtcNow - ActivityLifetime;
            await Activity.Where(e => e.At < oldest).ExecuteDeleteAsync(cancellationToken);
        }

        foreach (var entityEntry in entries)
        {
            if (entityEntry.State == EntityState.Added)
            {
                entityEntry.Entity.CreatedAt = DateTime.UtcNow;
                entityEntry.Entity.CreatedBy = _userContext?.UserId;
            }
            else if (entityEntry.State == EntityState.Modified)
            {
                entityEntry.Entity.LastModifiedAt = DateTime.UtcNow;
                entityEntry.Entity.LastModifiedBy = _userContext?.UserId;
            }
            else if (entityEntry.State == EntityState.Deleted)
            {
                entityEntry.State = EntityState.Modified;
                entityEntry.Entity.IsDeleted = true;
                entityEntry.Entity.LastModifiedAt = DateTime.UtcNow;
                entityEntry.Entity.LastModifiedBy = _userContext?.UserId;
            }

            if (entityEntry.Entity is User { IsDeleted: true } user)
            {
                user.MarkDeleted();
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(Entity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(ConvertFilterExpression<Entity>(e => !e.IsDeleted, entityType.ClrType));
            }
        }

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    private static System.Linq.Expressions.LambdaExpression ConvertFilterExpression<TInterface>(
        System.Linq.Expressions.Expression<Func<TInterface, bool>> filterExpression,
        Type entityType)
    {
        var newParam = System.Linq.Expressions.Expression.Parameter(entityType);
        var newBody = ReplacingExpressionVisitor.Replace(filterExpression.Parameters.Single(), newParam, filterExpression.Body);
        return System.Linq.Expressions.Expression.Lambda(newBody, newParam);
    }
}
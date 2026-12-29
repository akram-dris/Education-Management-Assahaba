using Microsoft.EntityFrameworkCore;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Features.Agreements;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Domain.Errors;
using QuranSchool.Infrastructure.Persistence;

namespace QuranSchool.Infrastructure.Repositories;

public class AgreementRepository : IAgreementRepository
{
    private readonly ApplicationDbContext _dbContext;

    public AgreementRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<ChildAgreementResponse>> GetByParentIdAsync(Guid parentId, CancellationToken cancellationToken = default)
    {
        var students = await Links().Where(l => l.ParentId == parentId).Select(l => l.Student!).ToListAsync(cancellationToken);
        var studentIds = students.Select(s => (Guid?)s.Id).ToList();
        // A student that is no longer linked to the parent is no longer theirs, whoever agreed.
        var agreements = await _dbContext.ChildAgreements.AsNoTracking()
            .Where(a => a.StudentId == null ? a.ParentId == parentId && a.ChildName != null : studentIds.Contains(a.StudentId))
            .ToListAsync(cancellationToken);
        var latest = await GetLatestAsync(agreements, cancellationToken);
        var parent = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == parentId, cancellationToken);
        return Describe(students, agreements, latest, _ => parent)
            .OrderBy(c => c.ChildName)
            .ToList();
    }

    public async Task<List<ChildAgreementResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var parents = await _dbContext.Users.AsNoTracking().Where(u => u.Role == UserRole.Parent).ToListAsync(cancellationToken);
        var parentIds = parents.Select(p => p.Id).ToHashSet();
        var students = await _dbContext.Users.AsNoTracking().Where(u => u.Role == UserRole.Student).ToListAsync(cancellationToken);
        var studentIds = students.Select(s => s.Id).ToHashSet();
        var parentsOf = (await Links().Select(l => new { l.ParentId, l.StudentId }).ToListAsync(cancellationToken))
            .Where(l => parentIds.Contains(l.ParentId))
            .ToLookup(l => l.StudentId, l => l.ParentId);

        // Without the children who left, and those that a deleted parent never brought to the school.
        var agreements = (await _dbContext.ChildAgreements.AsNoTracking().ToListAsync(cancellationToken))
            .Where(a => a.StudentId is { } id ? studentIds.Contains(id) : a.ChildName is not null && parentIds.Contains(a.ParentId))
            .ToList();
        var latest = await GetLatestAsync(agreements, cancellationToken);
        var rows = Describe(
            students, agreements, latest,
            studentId => parents.Where(p => parentsOf[studentId].Contains(p.Id)).MinBy(p => p.FullName)).ToList();

        var withChild = rows.Select(r => r.ParentId)
            .Concat(parentsOf.Where(p => studentIds.Contains(p.Key)).SelectMany(p => p.Cast<Guid?>()))
            .Concat(agreements.Where(a => a.StudentId is null).Select(a => (Guid?)a.ParentId))
            .ToHashSet();
        var refusals = (await _dbContext.AgreementDecisions.AsNoTracking()
                .Where(d => d.AgreementId == null)
                .ToListAsync(cancellationToken))
            .GroupBy(d => d.ParentId)
            .ToDictionary(g => g.Key, g => g.MaxBy(d => d.Id)!);
        rows.AddRange(parents.Where(p => !withChild.Contains(p.Id)).Select(p =>
        {
            var refusal = refusals.GetValueOrDefault(p.Id);
            return new ChildAgreementResponse(
                null, null, null, p.Id, p.FullName, refusal?.Answer.ToString() ?? AgreementStatus.Waiting,
                refusal?.At, refusal?.TextVersion, refusal?.Language, refusal is null);
        }));

        return rows.OrderBy(r => r.ParentName).ThenBy(r => r.ChildName).ToList();
    }

    public async Task<List<AgreementDecisionResponse>> GetHistoryAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        return await (
            from agreement in _dbContext.ChildAgreements
            where agreement.StudentId == studentId
            join decision in _dbContext.AgreementDecisions on (Guid?)agreement.Id equals decision.AgreementId
            // The history keeps the name of a parent whose account was deleted.
            join parent in _dbContext.Users.IgnoreQueryFilters() on decision.ParentId equals parent.Id
            orderby decision.Id descending
            select new AgreementDecisionResponse(
                decision.Answer.ToString(), parent.FullName, decision.At, decision.TextVersion, decision.Language))
            .ToListAsync(cancellationToken);
    }

    public async Task<AgreementDecision?> GetLatestOfParentAsync(Guid parentId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.AgreementDecisions.AsNoTracking()
            .Where(d => d.ParentId == parentId)
            .OrderByDescending(d => d.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<AgreementDecision?> GetLatestAsync(Guid agreementId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.AgreementDecisions.AsNoTracking()
            .Where(d => d.AgreementId == agreementId)
            .OrderByDescending(d => d.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ChildAgreement?> GetAsync(Guid agreementId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ChildAgreements.FirstOrDefaultAsync(
            a => a.Id == agreementId && (a.StudentId != null || a.ChildName != null), cancellationToken);
    }

    public async Task<bool> IsLoginBlockedAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var latest = await _dbContext.AgreementDecisions
            .Where(d => _dbContext.ChildAgreements.Any(a => a.Id == d.AgreementId && a.StudentId == studentId))
            .OrderByDescending(d => d.Id)
            .Select(d => (AgreementAnswer?)d.Answer)
            .FirstOrDefaultAsync(cancellationToken);
        return latest is AgreementAnswer.Refused or AgreementAnswer.Withdrawn;
    }

    public async Task AddAsync(
        IReadOnlyCollection<ChildAgreement> children,
        IReadOnlyCollection<AgreementDecision> decisions,
        User? loggedOut = null,
        CancellationToken cancellationToken = default)
    {
        _dbContext.ChildAgreements.AddRange(children);
        _dbContext.AgreementDecisions.AddRange(decisions);
        loggedOut?.EndSessions();
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Result> OpenAccountAsync(
        User student, ParentStudent link, ChildAgreement agreement, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        // A new decision, or another admin, has to wait until this is saved.
        var current = await _dbContext.ChildAgreements
            .FromSql($"""SELECT * FROM "ChildAgreements" WHERE "Id" = {agreement.Id} FOR UPDATE""")
            .AsNoTracking()
            .SingleAsync(cancellationToken);
        if (current.StudentId is not null)
        {
            return Result.Failure(DomainErrors.Agreement.AccountExists);
        }

        if ((await GetLatestAsync(agreement.Id, cancellationToken))?.Answer != AgreementAnswer.Agreed)
        {
            return Result.Failure(DomainErrors.Agreement.Required);
        }

        // First the student alone, because the activity log looks up the name for the link.
        _dbContext.Users.Add(student);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _dbContext.ParentStudents.Add(link);
        agreement.OpenAccount(student.Id);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }

    /// <summary>Without the students whose account was deleted.</summary>
    private IQueryable<ParentStudent> Links() => _dbContext.ParentStudents.AsNoTracking().Where(l => !l.Student!.IsDeleted);

    private async Task<Dictionary<Guid, Latest>> GetLatestAsync(List<ChildAgreement> agreements, CancellationToken cancellationToken)
    {
        var ids = agreements.Select(a => (Guid?)a.Id).ToList();
        var decisions = await (
            from decision in _dbContext.AgreementDecisions.AsNoTracking()
            where ids.Contains(decision.AgreementId)
            join parent in _dbContext.Users.IgnoreQueryFilters() on decision.ParentId equals parent.Id
            select new Latest(decision, parent.FullName)).ToListAsync(cancellationToken);
        return decisions.GroupBy(d => d.Decision.AgreementId!.Value)
            .ToDictionary(g => g.Key, g => g.MaxBy(d => d.Decision.Id)!);
    }

    private static IEnumerable<ChildAgreementResponse> Describe(
        List<User> students, List<ChildAgreement> agreements, Dictionary<Guid, Latest> latest, Func<Guid, User?> parentOf)
    {
        var names = students.ToDictionary(s => s.Id, s => s.FullName);
        foreach (var agreement in agreements)
        {
            var (decision, parentName) = latest[agreement.Id];
            yield return new ChildAgreementResponse(
                agreement.Id,
                agreement.StudentId,
                agreement.StudentId is { } id ? names[id] : agreement.ChildName,
                decision.ParentId,
                parentName,
                decision.Answer.ToString(),
                decision.At,
                decision.TextVersion,
                decision.Language,
                decision.Answer == AgreementAnswer.Agreed && decision.TextVersion < AgreementText.CurrentVersion);
        }

        var asked = agreements.Select(a => a.StudentId).ToHashSet();
        foreach (var student in students.Where(s => !asked.Contains(s.Id)))
        {
            var parent = parentOf(student.Id);
            yield return new ChildAgreementResponse(
                null, student.Id, student.FullName, parent?.Id, parent?.FullName, AgreementStatus.Waiting, null, null, null, true);
        }
    }

    private sealed record Latest(AgreementDecision Decision, string ParentName);
}

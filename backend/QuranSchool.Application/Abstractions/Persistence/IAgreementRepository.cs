using QuranSchool.Domain.Abstractions;
using QuranSchool.Application.Features.Agreements;
using QuranSchool.Domain.Entities;

namespace QuranSchool.Application.Abstractions.Persistence;

public interface IAgreementRepository
{
    /// <summary>Every child of this parent: with an account, or only with an agreement.</summary>
    Task<List<ChildAgreementResponse>> GetByParentIdAsync(Guid parentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every child of the school. A parent without a child has one row too, without a name, so admins see whom they wait for.
    /// </summary>
    Task<List<ChildAgreementResponse>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>What parents decided about this student, the newest first.</summary>
    Task<List<AgreementDecisionResponse>> GetHistoryAsync(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>The newest answer of this parent about any child. Null when they never answered.</summary>
    Task<AgreementDecision?> GetLatestOfParentAsync(Guid parentId, CancellationToken cancellationToken = default);

    /// <summary>The newest answer about this child.</summary>
    Task<AgreementDecision?> GetLatestAsync(Guid agreementId, CancellationToken cancellationToken = default);

    Task<ChildAgreement?> GetAsync(Guid agreementId, CancellationToken cancellationToken = default);

    /// <summary>Whether a parent refused or withdrew. A student whose parents were never asked can log in.</summary>
    Task<bool> IsLoginBlockedAsync(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>Saves the children and the decisions about them together. A student who is no longer allowed is logged out.</summary>
    Task AddAsync(
        IReadOnlyCollection<ChildAgreement> children,
        IReadOnlyCollection<AgreementDecision> decisions,
        User? loggedOut = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds the student, the link to the parent and the use of the agreement together.
    /// Fails when, at the same moment, somebody else used the agreement or the parent took it back.
    /// </summary>
    Task<Result> OpenAccountAsync(User student, ParentStudent link, ChildAgreement agreement, CancellationToken cancellationToken = default);
}

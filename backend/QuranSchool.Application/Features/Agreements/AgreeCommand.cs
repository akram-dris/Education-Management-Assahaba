using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Agreements;

/// <summary>One of the first three says which child it is.</summary>
/// <param name="AgreementId">A child that this parent answered for before.</param>
/// <param name="StudentId">A child with an account, whose parents were never asked.</param>
/// <param name="FullName">A child that the school does not know yet.</param>
/// <param name="Agrees">Whether the parent ticked the box of this child.</param>
public record AgreedChild(Guid? AgreementId = null, Guid? StudentId = null, string? FullName = null, bool Agrees = false);

/// <summary>Saves all of the children, or none of them when one is refused.</summary>
public record AgreeCommand(Guid ParentId, IReadOnlyList<AgreedChild> Children, int TextVersion, string Language) : IRequest<Result>;

public sealed class AgreeCommandHandler(IAgreementRepository agreements) : IRequestHandler<AgreeCommand, Result>
{
    public const int MaxChildren = 10;

    public async Task<Result> Handle(AgreeCommand request, CancellationToken cancellationToken)
    {
        if (AgreementRules.CheckText(request.TextVersion, request.Language) is { } textError)
        {
            return Result.Failure(textError);
        }

        if (request.Children is not { Count: >= 1 and <= MaxChildren })
        {
            return Result.Failure(DomainErrors.Agreement.InvalidCount);
        }

        // The app never sends an empty one, but somebody else could.
        if (request.Children.Any(c => c is null))
        {
            return Result.Failure(DomainErrors.Agreement.InvalidChild);
        }

        if (request.Children.Any(c => !c.Agrees))
        {
            return Result.Failure(DomainErrors.Agreement.NotTicked);
        }

        var mine = await agreements.GetByParentIdAsync(request.ParentId, cancellationToken);
        var names = mine.Select(c => AgreementRules.Simplify(c.ChildName)).ToHashSet();
        var answered = new HashSet<ChildAgreementResponse>();
        var children = new List<ChildAgreement>();
        var decisions = new List<AgreementDecision>();
        foreach (var child in request.Children)
        {
            Guid agreementId;
            if (child.AgreementId is null && child.StudentId is null)
            {
                var name = child.FullName?.Trim();
                if (string.IsNullOrEmpty(name) || name.Length > ChildAgreement.MaxNameLength)
                {
                    return Result.Failure(DomainErrors.Agreement.InvalidChild);
                }

                // Also when an answer got lost on the way and the app sends it again.
                if (!names.Add(AgreementRules.Simplify(name)))
                {
                    return Result.Failure(DomainErrors.Agreement.AlreadyAgreed);
                }

                var added = ChildAgreement.ForNewChild(request.ParentId, name);
                children.Add(added);
                agreementId = added.Id;
            }
            else
            {
                if (AgreementRules.Find(mine, child.AgreementId, child.StudentId) is not { } known)
                {
                    return Result.Failure(DomainErrors.Agreement.NotFound);
                }

                if (!answered.Add(known) || (known.Status == nameof(AgreementAnswer.Agreed) && !known.MustAnswer))
                {
                    return Result.Failure(DomainErrors.Agreement.AlreadyAgreed);
                }

                agreementId = AgreementRules.IdOf(known, request.ParentId, children);
            }

            decisions.Add(new AgreementDecision(
                agreementId, request.ParentId, AgreementAnswer.Agreed, request.TextVersion, request.Language));
        }

        await agreements.AddAsync(children, decisions, cancellationToken: cancellationToken);
        return Result.Success();
    }
}

internal static class AgreementRules
{
    public static Error? CheckText(int version, string language) =>
        version != AgreementText.CurrentVersion ? DomainErrors.Agreement.OldText
        : !AgreementText.Languages.Contains(language) ? DomainErrors.Agreement.UnknownLanguage
        : null;

    /// <summary>Only looks at the parent's own children, so an ID of somebody else is never found.</summary>
    public static ChildAgreementResponse? Find(List<ChildAgreementResponse> mine, Guid? agreementId, Guid? studentId) =>
        mine.FirstOrDefault(c => agreementId is not null ? c.Id == agreementId : studentId is not null && c.StudentId == studentId);

    /// <summary>A student who had an account before gets an agreement with the first answer.</summary>
    public static Guid IdOf(ChildAgreementResponse child, Guid parentId, List<ChildAgreement> added)
    {
        if (child.Id is { } id)
        {
            return id;
        }

        var agreement = ChildAgreement.ForStudent(parentId, child.StudentId!.Value);
        added.Add(agreement);
        return agreement.Id;
    }

    public static string Simplify(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}

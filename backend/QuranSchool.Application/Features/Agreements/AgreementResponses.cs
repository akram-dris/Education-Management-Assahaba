namespace QuranSchool.Application.Features.Agreements;

public static class AgreementStatus
{
    /// <summary>No parent answered yet. The others are the names of <see cref="Domain.Entities.AgreementAnswer"/>.</summary>
    public const string Waiting = "Waiting";
}

/// <summary>A child, and the newest decision about it.</summary>
/// <param name="Id">Null when nothing was decided yet.</param>
/// <param name="StudentId">Null when the child has no account.</param>
/// <param name="ChildName">Null when no parent agreed yet, so the school does not know the name.</param>
/// <param name="ParentId">Who decided, or who has to. Null for a student without a parent.</param>
/// <param name="Status">Waiting, Agreed, Refused or Withdrawn.</param>
/// <param name="MustAnswer">The parent was never asked, or the text has changed since.</param>
public record ChildAgreementResponse(
    Guid? Id,
    Guid? StudentId,
    string? ChildName,
    Guid? ParentId,
    string? ParentName,
    string Status,
    DateTime? DecidedAt,
    int? TextVersion,
    string? Language,
    bool MustAnswer);

/// <summary>One line of the history.</summary>
public record AgreementDecisionResponse(string Answer, string ParentName, DateTime At, int TextVersion, string Language);

/// <param name="TextVersion">The text that parents must read now.</param>
/// <param name="HasAnswered">Whether this parent ever agreed or refused.</param>
/// <param name="HasRefused">Whether the last answer was a refusal before giving a name.</param>
public record MyAgreementsResponse(int TextVersion, bool HasAnswered, bool HasRefused, List<ChildAgreementResponse> Children);

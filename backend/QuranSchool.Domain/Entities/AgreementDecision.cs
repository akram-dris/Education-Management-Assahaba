namespace QuranSchool.Domain.Entities;

public enum AgreementAnswer
{
    Agreed,
    Refused,
    Withdrawn
}

/// <summary>
/// One decision of a parent. It is only ever added: the newest one of a child counts, and the older ones are the history.
/// </summary>
public class AgreementDecision
{
    public AgreementDecision(Guid? agreementId, Guid parentId, AgreementAnswer answer, int textVersion, string language)
    {
        AgreementId = agreementId;
        ParentId = parentId;
        Answer = answer;
        TextVersion = textVersion;
        Language = language;
    }

    private AgreementDecision()
    {
    }

    /// <summary>Counts up, so the highest one is the newest.</summary>
    public long Id { get; private set; }

    /// <summary>The child. Null when a parent refused before giving a name, because that name is not kept.</summary>
    public Guid? AgreementId { get; private set; }

    /// <summary>Who decided. Not always the parent who told the school about the child.</summary>
    public Guid ParentId { get; private set; }
    public AgreementAnswer Answer { get; private set; }
    public DateTime At { get; private set; } = DateTime.UtcNow;

    /// <summary>The text the parent read: see <see cref="AgreementText"/>.</summary>
    public int TextVersion { get; private set; }
    public string Language { get; private set; } = string.Empty;
}

/// <summary>The text that parents agree to. The app has the words, in lib/features/agreements of its project.</summary>
public static class AgreementText
{
    /// <summary>
    /// Raise it when the text says something new, together with the text in the app. Parents are then asked again,
    /// and the old decisions keep the version they were made with.
    /// </summary>
    public const int CurrentVersion = 1;

    public static readonly IReadOnlyList<string> Languages = ["en", "fr"];
}

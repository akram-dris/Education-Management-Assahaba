namespace QuranSchool.Domain.Entities;

/// <summary>
/// A child that a parent decided about. What was decided, and when, is in <see cref="AgreementDecision"/>.
/// Not an <see cref="Abstractions.Entity"/>: it belongs to the parent, not to what admins manage.
/// </summary>
public class ChildAgreement
{
    public const int MaxNameLength = 100;

    private ChildAgreement()
    {
    }

    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>The parent who told the school about this child.</summary>
    public Guid ParentId { get; private set; }

    /// <summary>What the parent typed. Empty once the child has an account, so the name is kept in one place only.</summary>
    public string? ChildName { get; private set; }

    /// <summary>
    /// The account of the child. Null until an admin opens it, and again when the child was erased. Then there is no name
    /// either: only the decisions stay, and they do not say which child it was.
    /// </summary>
    public Guid? StudentId { get; private set; }

    /// <summary>A child without an account.</summary>
    public static ChildAgreement ForNewChild(Guid parentId, string childName) =>
        new() { ParentId = parentId, ChildName = childName.Trim() };

    /// <summary>A student who had an account before parents were asked.</summary>
    public static ChildAgreement ForStudent(Guid parentId, Guid studentId) =>
        new() { ParentId = parentId, StudentId = studentId };

    public void OpenAccount(Guid studentId)
    {
        StudentId = studentId;
        ChildName = null;
    }
}

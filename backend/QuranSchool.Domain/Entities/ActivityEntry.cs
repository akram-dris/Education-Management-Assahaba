namespace QuranSchool.Domain.Entities;

public enum ActivityAction
{
    Added,
    Changed,
    Deleted
}

/// <summary>What an admin changed. It is only ever added, and it never has the values themselves, such as a password.</summary>
public class ActivityEntry
{
    public const int MaxNameLength = 500;
    public const int MaxFieldsLength = 500;

    public ActivityEntry(Guid adminId, string adminName, ActivityAction action, string kind, Guid itemId, string name, string fields, Guid? studentId = null)
    {
        AdminId = adminId;
        AdminName = adminName;
        Action = action;
        Kind = kind;
        ItemId = itemId;
        StudentId = studentId;
        Name = name.Length > MaxNameLength ? name[..MaxNameLength] : name;
        Fields = fields.Length > MaxFieldsLength ? fields[..MaxFieldsLength] : fields;
    }

    private ActivityEntry()
    {
    }

    public long Id { get; private set; }
    public DateTime At { get; private set; } = DateTime.UtcNow;
    public Guid AdminId { get; private set; }

    /// <summary>The names at that moment, because the admin or the item can be renamed or deleted later.</summary>
    public string AdminName { get; private set; } = string.Empty;
    public ActivityAction Action { get; private set; }

    /// <summary>For example "Person" or "Class".</summary>
    public string Kind { get; private set; } = string.Empty;
    public Guid ItemId { get; private set; }

    /// <summary>The student whose name is in <see cref="Name"/>. Both are removed when the student is erased.</summary>
    public Guid? StudentId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>The names of the changed fields, with a comma between them. Empty unless something was changed.</summary>
    public string Fields { get; private set; } = string.Empty;
}

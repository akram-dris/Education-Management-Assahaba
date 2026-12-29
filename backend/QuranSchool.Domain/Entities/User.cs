using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Enums;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Domain.Entities;

public class User : Entity
{
    private User(string username, string passwordHash, string fullName, UserRole role)
    {
        Username = username;
        PasswordHash = passwordHash;
        FullName = fullName;
        Role = role;
    }

    private User()
    {
    }

    public string Username { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public string? Email { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? Address { get; private set; }

    /// <summary>The uploaded file with the user's photo.</summary>
    public Guid? PhotoId { get; private set; }

    /// <summary>When the user asked to delete their account. An admin has to accept it.</summary>
    public DateTime? DeletionRequestedAt { get; private set; }

    /// <summary>When the account was deleted. A student is erased some time after that.</summary>
    public DateTime? DeletedAt { get; private set; }

    /// <summary>Changes with the password, and when the user may no longer log in. Sessions that were made for an older version are refused.</summary>
    public int SessionVersion { get; private set; }

    public static Result<User> Create(string username, string passwordHash, string fullName, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return Result<User>.Failure(DomainErrors.User.EmptyUsername);
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return Result<User>.Failure(DomainErrors.User.EmptyPassword);
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            return Result<User>.Failure(DomainErrors.User.EmptyFullName);
        }

        return new User(username, passwordHash, fullName, role);
    }

    /// <summary>Replaces the contact details. An empty value removes the detail.</summary>
    public void UpdateContactDetails(string? email, string? phoneNumber, string? address)
    {
        Email = TrimToNull(email);
        PhoneNumber = TrimToNull(phoneNumber);
        Address = TrimToNull(address);
    }

    /// <summary>Replaces the photo, or removes it when <paramref name="photoId"/> is null.</summary>
    public void SetPhoto(Guid? photoId) => PhotoId = photoId;

    /// <summary>Asks to delete the account. Asking again keeps the first date.</summary>
    public void RequestDeletion() => DeletionRequestedAt ??= DateTime.UtcNow;

    public void ClearDeletionRequest() => DeletionRequestedAt = null;

    /// <summary>Remembers when the account was deleted. The first date counts.</summary>
    public void MarkDeleted() => DeletedAt ??= DateTime.UtcNow;

    /// <summary>Logs the user out everywhere.</summary>
    public void EndSessions() => SessionVersion++;

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public Result Update(string fullName, string? passwordHash)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return Result.Failure(DomainErrors.User.EmptyFullName);
        }

        FullName = fullName;

        if (!string.IsNullOrWhiteSpace(passwordHash))
        {
            PasswordHash = passwordHash;
            SessionVersion++;
        }

        return Result.Success();
    }
}
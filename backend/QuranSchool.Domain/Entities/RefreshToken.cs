namespace QuranSchool.Domain.Entities;

/// <summary>
/// Lets a phone get a new session without the password. Only a hash is kept, so the database cannot be used to log in.
/// Not an <see cref="Abstractions.Entity"/>: a removed one must really be gone.
/// </summary>
public class RefreshToken
{
    /// <summary>How long it works when nobody opens the app.</summary>
    public static readonly TimeSpan IdleLifetime = TimeSpan.FromDays(60);
    public static readonly TimeSpan MaxLifetime = TimeSpan.FromDays(365);

    public RefreshToken(string tokenHash, Guid userId, int sessionVersion)
    {
        TokenHash = tokenHash;
        UserId = userId;
        SessionVersion = sessionVersion;
        CreatedAt = DateTime.UtcNow;
        ExpiresAt = CreatedAt + IdleLifetime;
    }

    public string TokenHash { get; private set; }
    public Guid UserId { get; private set; }

    /// <summary>The <see cref="User.SessionVersion"/> it was made for. It stops working when the user's version changes.</summary>
    public int SessionVersion { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    public bool IsValidFor(User user) => ExpiresAt > DateTime.UtcNow && SessionVersion == user.SessionVersion;

    /// <summary>Starts the idle time again.</summary>
    public void Extend()
    {
        var idle = DateTime.UtcNow + IdleLifetime;
        var max = CreatedAt + MaxLifetime;
        ExpiresAt = idle < max ? idle : max;
    }
}

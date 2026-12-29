namespace QuranSchool.Application.Abstractions.Authentication;

/// <summary>Stops people who guess passwords.</summary>
public interface ILoginAttempts
{
    /// <summary>Counts one try. Returns false when there were too many wrong passwords.</summary>
    bool TryStart(string username, string address);

    /// <summary>The password of the last try was right, so it does not count.</summary>
    void Succeed(string username, string address);
}

namespace QuranSchool.Application.Abstractions.Authentication;

public interface IUserContext
{
    Guid UserId { get; }
    bool IsAdmin { get; }

    /// <summary>Where the request comes from.</summary>
    string ClientAddress { get; }
}

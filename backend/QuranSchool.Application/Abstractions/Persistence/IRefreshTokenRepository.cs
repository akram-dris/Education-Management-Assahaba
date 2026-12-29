using QuranSchool.Domain.Entities;

namespace QuranSchool.Application.Abstractions.Persistence;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetAsync(string tokenHash, CancellationToken cancellationToken = default);

    /// <summary>Saves it, and removes the ones of the user that no longer work.</summary>
    Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default);
    Task UpdateAsync(RefreshToken token, CancellationToken cancellationToken = default);
    Task DeleteAsync(string tokenHash, CancellationToken cancellationToken = default);
}

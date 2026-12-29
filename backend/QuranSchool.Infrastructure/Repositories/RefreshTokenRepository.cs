using Microsoft.EntityFrameworkCore;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Entities;
using QuranSchool.Infrastructure.Persistence;

namespace QuranSchool.Infrastructure.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly ApplicationDbContext _dbContext;

    public RefreshTokenRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<RefreshToken?> GetAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        return await _dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
    }

    public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        await _dbContext.RefreshTokens
            .Where(t => t.UserId == token.UserId && (t.ExpiresAt <= now || t.SessionVersion != token.SessionVersion))
            .ExecuteDeleteAsync(cancellationToken);
        await _dbContext.RefreshTokens.AddAsync(token, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(RefreshToken token, CancellationToken cancellationToken = default)
    {
        // Does nothing when it was removed by a logout at the same moment.
        await _dbContext.RefreshTokens
            .Where(t => t.TokenHash == token.TokenHash)
            .ExecuteUpdateAsync(t => t.SetProperty(x => x.ExpiresAt, token.ExpiresAt), cancellationToken);
    }

    public async Task DeleteAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        await _dbContext.RefreshTokens.Where(t => t.TokenHash == tokenHash).ExecuteDeleteAsync(cancellationToken);
    }
}

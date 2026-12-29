using Microsoft.EntityFrameworkCore;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Entities;
using QuranSchool.Infrastructure.Persistence;

namespace QuranSchool.Infrastructure.Repositories;

public class NewsRepository : INewsRepository
{
    private readonly ApplicationDbContext _dbContext;

    public NewsRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<NewsItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.News.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
    }

    public async Task<List<NewsItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.News
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsNewsImageAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.News.AnyAsync(n => n.ImageId == fileId, cancellationToken);
    }

    public async Task AddAsync(NewsItem item, CancellationToken cancellationToken = default)
    {
        await _dbContext.News.AddAsync(item, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(NewsItem item, CancellationToken cancellationToken = default)
    {
        _dbContext.News.Update(item);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(NewsItem item, CancellationToken cancellationToken = default)
    {
        _dbContext.News.Remove(item);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

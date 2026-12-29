using QuranSchool.Domain.Entities;

namespace QuranSchool.Application.Abstractions.Persistence;

public interface INewsRepository
{
    Task<NewsItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<NewsItem>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> IsNewsImageAsync(Guid fileId, CancellationToken cancellationToken = default);
    Task AddAsync(NewsItem item, CancellationToken cancellationToken = default);
    Task UpdateAsync(NewsItem item, CancellationToken cancellationToken = default);
    Task DeleteAsync(NewsItem item, CancellationToken cancellationToken = default);
}

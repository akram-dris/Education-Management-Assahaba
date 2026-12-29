using Microsoft.EntityFrameworkCore;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;

namespace QuranSchool.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _dbContext;

    public UserRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<User?> GetByPhotoIdAsync(Guid photoId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .FirstOrDefaultAsync(u => u.PhotoId == photoId, cancellationToken);
    }

    public async Task<int?> GetSessionVersionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .Where(u => u.Id == id)
            .Select(u => (int?)u.SessionVersion)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
    }

    public async Task<PagedList<User>> GetPagedAsync(
        string? searchTerm, 
        UserRole? role, 
        int page, 
        int pageSize, 
        CancellationToken cancellationToken = default)
    {
        IQueryable<User> query = _dbContext.Users;

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(term) || u.Username.ToLower().Contains(term));
        }

        if (role.HasValue)
        {
            query = query.Where(u => u.Role == role.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        
        var items = await query
            .OrderBy(u => u.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedList<User>(items, page, pageSize, totalCount);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _dbContext.Users.AddAsync(user, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        _dbContext.Users.Update(user);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(User user, CancellationToken cancellationToken = default)
    {
        _dbContext.Users.Remove(user);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddParentStudentLinkAsync(ParentStudent parentStudent, CancellationToken cancellationToken = default)
    {
        await _dbContext.ParentStudents.AddAsync(parentStudent, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RemoveParentStudentLinkAsync(Guid parentId, Guid studentId, CancellationToken cancellationToken = default)
    {
        // Really deleted: the two IDs are the key, so a kept row would block a new link.
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var link = await _dbContext.ParentStudents.AsNoTracking()
            .FirstOrDefaultAsync(ps => ps.ParentId == parentId && ps.StudentId == studentId, cancellationToken);
        var removed = await _dbContext.ParentStudents
            .Where(ps => ps.ParentId == parentId && ps.StudentId == studentId)
            .ExecuteDeleteAsync(cancellationToken);
        if (link is null || removed == 0)
        {
            return false;
        }

        await _dbContext.RecordDeletedAsync(link, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> IsParentLinkedAsync(Guid parentId, Guid studentId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ParentStudents.AnyAsync(ps => ps.ParentId == parentId && ps.StudentId == studentId, cancellationToken);
    }

    public async Task<List<User>> GetAllByRoleAsync(UserRole role, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .Where(u => u.Role == role)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<User>> GetWithDeletionRequestAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .Where(u => u.DeletionRequestedAt != null)
            .OrderBy(u => u.DeletionRequestedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<User>> GetByParentIdAsync(Guid parentId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ParentStudents
            .Where(ps => ps.ParentId == parentId)
            .Select(ps => ps.Student!)
            .ToListAsync(cancellationToken);
    }
}

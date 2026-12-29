using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;

namespace QuranSchool.Application.Abstractions.Persistence;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>The user whose profile photo is this file.</summary>
    Task<User?> GetByPhotoIdAsync(Guid photoId, CancellationToken cancellationToken = default);
    /// <summary>The user's <see cref="User.SessionVersion"/>, or null when the user does not exist anymore.</summary>
    Task<int?> GetSessionVersionAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task UpdateAsync(User user, CancellationToken cancellationToken = default);
    Task DeleteAsync(User user, CancellationToken cancellationToken = default);
    Task AddParentStudentLinkAsync(ParentStudent parentStudent, CancellationToken cancellationToken = default);
    /// <summary>Returns false when they are not linked.</summary>
    Task<bool> RemoveParentStudentLinkAsync(Guid parentId, Guid studentId, CancellationToken cancellationToken = default);
    Task<bool> IsParentLinkedAsync(Guid parentId, Guid studentId, CancellationToken cancellationToken = default);
    Task<List<User>> GetAllByRoleAsync(UserRole role, CancellationToken cancellationToken = default);
    /// <summary>The users who asked to delete their account, the oldest request first.</summary>
    Task<List<User>> GetWithDeletionRequestAsync(CancellationToken cancellationToken = default);
    Task<List<User>> GetByParentIdAsync(Guid parentId, CancellationToken cancellationToken = default);
    Task<PagedList<User>> GetPagedAsync(
        string? searchTerm, 
        UserRole? role, 
        int page, 
        int pageSize, 
        CancellationToken cancellationToken = default);
}

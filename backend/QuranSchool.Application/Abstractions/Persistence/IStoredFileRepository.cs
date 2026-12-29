using QuranSchool.Domain.Entities;

namespace QuranSchool.Application.Abstractions.Persistence;

public interface IStoredFileRepository
{
    Task<StoredFile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The files with these IDs that the user owns and has not sent with anything yet.</summary>
    Task<List<StoredFile>> GetUnusedAsync(List<Guid> ids, Guid ownerId, CancellationToken cancellationToken = default);

    /// <summary>Whether the file belongs to a submission for one of the teacher's assignments.</summary>
    Task<bool> IsSubmittedToTeacherAsync(Guid id, Guid teacherId, CancellationToken cancellationToken = default);
    /// <summary>Whether the file belongs to an assignment of a group of which the user is the teacher, a student or a parent.</summary>
    Task<bool> IsAssignmentFileOfUserAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
    /// <summary>The size of everything the user has uploaded.</summary>
    Task<long> GetTotalSizeAsync(Guid ownerId, CancellationToken cancellationToken = default);
    Task AddAsync(StoredFile file, CancellationToken cancellationToken = default);
}

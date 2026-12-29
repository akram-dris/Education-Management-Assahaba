namespace QuranSchool.Application.Abstractions.Storage;

public interface IFileStorage
{
    /// <summary>Saves the file under a new unique name, and returns that name.</summary>
    Task<string> SaveFileAsync(Stream fileStream, string extension, CancellationToken cancellationToken = default);

    /// <summary>Whether the file fits, with enough space left for the rest of the server.</summary>
    bool HasRoomFor(long sizeInBytes);

    /// <summary>Opens a saved file, or returns null if it does not exist.</summary>
    Stream? OpenFile(string storageName);

    /// <summary>Deletes a saved file for good. Does nothing if it does not exist.</summary>
    void DeleteFile(string storageName);
}

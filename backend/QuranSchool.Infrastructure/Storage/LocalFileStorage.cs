using QuranSchool.Application.Abstractions.Storage;

namespace QuranSchool.Infrastructure.Storage;

public class LocalFileStorage : IFileStorage
{
    private const string UploadsFolder = "uploads";

    /// <summary>A database on a full disk stops working.</summary>
    private const long ReservedSpace = 1024L * 1024 * 1024;

    private static string UploadPath => Path.Combine(Directory.GetCurrentDirectory(), UploadsFolder);

    public async Task<string> SaveFileAsync(Stream fileStream, string extension, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(UploadPath);

        // The name sent by the user is never used on disk.
        var storageName = $"{Guid.NewGuid()}{extension}";

        await using var stream = new FileStream(Path.Combine(UploadPath, storageName), FileMode.CreateNew);
        await fileStream.CopyToAsync(stream, cancellationToken);

        return storageName;
    }

    public bool HasRoomFor(long sizeInBytes)
    {
        Directory.CreateDirectory(UploadPath);
        return new DriveInfo(UploadPath).AvailableFreeSpace - sizeInBytes > ReservedSpace;
    }

    public Stream? OpenFile(string storageName)
    {
        var path = PathOf(storageName);

        return File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)
            : null;
    }

    public void DeleteFile(string storageName)
    {
        // Deleting in a folder that does not exist is an error.
        Directory.CreateDirectory(UploadPath);
        File.Delete(PathOf(storageName));
    }

    /// <summary>GetFileName keeps the path inside the uploads folder.</summary>
    private static string PathOf(string storageName) => Path.Combine(UploadPath, Path.GetFileName(storageName));
}

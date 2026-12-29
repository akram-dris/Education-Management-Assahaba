using QuranSchool.Application.Features.Files;
using MediatR;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Abstractions.Storage;
using QuranSchool.Application.Features.Submissions;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Files.Upload;

public sealed class UploadFileCommandHandler : IRequestHandler<UploadFileCommand, Result<StoredFileResponse>>
{
    public const long MaxSizeInBytes = 10 * 1024 * 1024;

    /// <summary>All files of one student or parent together.</summary>
    public const long Quota = 500L * 1024 * 1024;

    /// <summary>Teachers and admins share files with everybody else.</summary>
    public const long StaffQuota = 2L * 1024 * 1024 * 1024;

    private readonly IFileStorage _fileStorage;
    private readonly IStoredFileRepository _fileRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUserContext _userContext;

    public UploadFileCommandHandler(
        IFileStorage fileStorage,
        IStoredFileRepository fileRepository,
        IUserRepository userRepository,
        IUserContext userContext)
    {
        _fileStorage = fileStorage;
        _fileRepository = fileRepository;
        _userRepository = userRepository;
        _userContext = userContext;
    }

    public async Task<Result<StoredFileResponse>> Handle(UploadFileCommand request, CancellationToken cancellationToken)
    {
        if (request.SizeInBytes <= 0)
        {
            return Result<StoredFileResponse>.Failure(DomainErrors.File.Empty);
        }

        if (request.SizeInBytes > MaxSizeInBytes)
        {
            return Result<StoredFileResponse>.Failure(DomainErrors.File.TooLarge);
        }

        var user = await _userRepository.GetByIdAsync(_userContext.UserId, cancellationToken);
        if (user is null)
        {
            return Result<StoredFileResponse>.Failure(DomainErrors.User.NotFound);
        }

        var quota = user.Role is UserRole.Teacher or UserRole.Admin ? StaffQuota : Quota;
        if (await _fileRepository.GetTotalSizeAsync(user.Id, cancellationToken) + request.SizeInBytes > quota)
        {
            return Result<StoredFileResponse>.Failure(DomainErrors.File.QuotaExceeded);
        }

        if (!_fileStorage.HasRoomFor(request.SizeInBytes))
        {
            return Result<StoredFileResponse>.Failure(DomainErrors.File.StorageFull);
        }

        var type = await FileType.DetectAsync(request.Content, cancellationToken);
        if (type is null)
        {
            return Result<StoredFileResponse>.Failure(DomainErrors.File.InvalidType);
        }

        var storageName = await _fileStorage.SaveFileAsync(request.Content, type.Extensions[0], cancellationToken);

        var fileResult = StoredFile.Create(
            _userContext.UserId,
            type.CleanFileName(request.FileName, StoredFile.MaxFileNameLength),
            storageName,
            type.ContentType,
            request.SizeInBytes);

        if (fileResult.IsFailure)
        {
            return Result<StoredFileResponse>.Failure(fileResult.Error);
        }

        var file = fileResult.Value;
        await _fileRepository.AddAsync(file, cancellationToken);

        return new StoredFileResponse(file.Id, file.FileName, file.ContentType, file.SizeInBytes);
    }
}

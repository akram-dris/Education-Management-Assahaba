using FluentAssertions;
using NSubstitute;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Abstractions.Storage;
using QuranSchool.Application.Features.Files.Upload;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Domain.Errors;
using Xunit;

namespace QuranSchool.UnitTests.Features.Files;

public class UploadFileCommandHandlerTests
{
    private static readonly byte[] Pdf = "%PDF-1.7 homework"u8.ToArray();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly IStoredFileRepository _files = Substitute.For<IStoredFileRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();

    [Theory]
    [InlineData(UserRole.Student, UploadFileCommandHandler.Quota)]
    [InlineData(UserRole.Parent, UploadFileCommandHandler.Quota)]
    [InlineData(UserRole.Teacher, UploadFileCommandHandler.StaffQuota)]
    public async Task Handle_ShouldStopAtTheQuota(UserRole role, long quota)
    {
        _storage.HasRoomFor(Arg.Any<long>()).Returns(true);

        (await UploadAsync(role, quota - Pdf.Length)).Should().BeNull();
        (await UploadAsync(role, quota - Pdf.Length + 1)).Should().Be(DomainErrors.File.QuotaExceeded.Code);
    }

    [Fact]
    public async Task Handle_ShouldKeepSpaceForTheDatabase()
    {
        _storage.HasRoomFor(Arg.Any<long>()).Returns(false);

        (await UploadAsync(UserRole.Admin, 0)).Should().Be(DomainErrors.File.StorageFull.Code);
        await _storage.DidNotReceive().SaveFileAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Returns the code of the error, or null when it was saved.</summary>
    private async Task<string?> UploadAsync(UserRole role, long alreadyUsed)
    {
        var user = User.Create("user", "hash", "User", role).Value;
        var context = Substitute.For<IUserContext>();
        context.UserId.Returns(user.Id);
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        _files.GetTotalSizeAsync(user.Id, Arg.Any<CancellationToken>()).Returns(alreadyUsed);
        _storage.SaveFileAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns("stored.pdf");

        var handler = new UploadFileCommandHandler(_storage, _files, _users, context);
        var result = await handler.Handle(
            new UploadFileCommand(new MemoryStream(Pdf), "homework.pdf", Pdf.Length), default);
        return result.IsFailure ? result.Error.Code : null;
    }
}

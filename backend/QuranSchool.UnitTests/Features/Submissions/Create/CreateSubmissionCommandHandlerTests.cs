using FluentAssertions;
using NSubstitute;
using Xunit;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Common;
using QuranSchool.Application.Features.Submissions.Create;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Errors;

namespace QuranSchool.UnitTests.Features.Submissions.Create;

public class CreateSubmissionCommandHandlerTests
{
    private readonly ISubmissionRepository _submissionRepositoryMock = Substitute.For<ISubmissionRepository>();
    private readonly IAssignmentRepository _assignmentRepositoryMock = Substitute.For<IAssignmentRepository>();
    private readonly IEnrollmentRepository _enrollmentRepositoryMock = Substitute.For<IEnrollmentRepository>();
    private readonly IStoredFileRepository _fileRepositoryMock = Substitute.For<IStoredFileRepository>();
    private readonly CreateSubmissionCommandHandler _handler;

    public CreateSubmissionCommandHandlerTests()
    {
        _handler = new CreateSubmissionCommandHandler(
            _submissionRepositoryMock,
            _assignmentRepositoryMock,
            _enrollmentRepositoryMock,
            _fileRepositoryMock);
    }

    private static CreateSubmissionCommand Command(string? text = "Answer", List<Guid>? fileIds = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Title", text, null, fileIds);

    private void SetupAssignment(CreateSubmissionCommand command, int dueInDays = 1, bool isEnrolled = true)
    {
        var allocation = Allocation.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).Value;
        var assignment = Assignment.Create(allocation.Id, "T", "D", SchoolDate.Today.AddDays(dueInDays)).Value;
        assignment.Allocation = allocation;

        _assignmentRepositoryMock.GetByIdAsync(command.AssignmentId).Returns(assignment);
        _enrollmentRepositoryMock.ExistsAsync(command.StudentId, allocation.ClassId).Returns(isEnrolled);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenAssignmentNotFound()
    {
        var command = Command();
        _assignmentRepositoryMock.GetByIdAsync(command.AssignmentId).Returns((Assignment?)null);

        var result = await _handler.Handle(command, default);

        result.Error.Should().Be(DomainErrors.Assignment.NotFound);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenStudentIsNotEnrolled()
    {
        var command = Command();
        SetupAssignment(command, isEnrolled: false);

        var result = await _handler.Handle(command, default);

        result.Error.Should().Be(DomainErrors.Submission.NotEnrolled);
        await _submissionRepositoryMock.DidNotReceive().AddAsync(Arg.Any<Submission>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenDueDatePassed()
    {
        var command = Command();
        SetupAssignment(command, dueInDays: -1);

        var result = await _handler.Handle(command, default);

        result.Error.Should().Be(DomainErrors.Assignment.PastDueDate);
    }

    [Fact]
    public async Task Handle_ShouldAcceptTheAnswer_OnTheDueDate()
    {
        var command = Command();
        SetupAssignment(command, dueInDays: 0);

        var result = await _handler.Handle(command, default);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenAlreadySubmitted()
    {
        var command = Command();
        SetupAssignment(command);
        _submissionRepositoryMock.ExistsAsync(command.StudentId, command.AssignmentId).Returns(true);

        var result = await _handler.Handle(command, default);

        result.Error.Should().Be(DomainErrors.Submission.AlreadySubmitted);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenAnswerAndFilesAreEmpty()
    {
        var command = Command(text: "");
        SetupAssignment(command);

        var result = await _handler.Handle(command, default);

        result.Error.Should().Be(DomainErrors.Submission.EmptyAnswer);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenAFileCannotBeUsed()
    {
        var command = Command(fileIds: [Guid.NewGuid()]);
        SetupAssignment(command);
        _fileRepositoryMock.GetUnusedAsync(Arg.Any<List<Guid>>(), command.StudentId).Returns([]);

        var result = await _handler.Handle(command, default);

        result.Error.Should().Be(DomainErrors.Submission.InvalidFiles);
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenThereIsOnlyText()
    {
        var command = Command();
        SetupAssignment(command);

        var result = await _handler.Handle(command, default);

        result.IsSuccess.Should().BeTrue();
        await _submissionRepositoryMock.Received(1).AddAsync(
            Arg.Is<Submission>(s => s.AnswerTitle == "Title" && s.AnswerText == "Answer"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenThereAreOnlyFiles()
    {
        var file = StoredFile.Create(Guid.NewGuid(), "a.pdf", "b.pdf", "application/pdf", 1).Value;
        var command = Command(text: null, fileIds: [file.Id, file.Id]);
        SetupAssignment(command);
        _fileRepositoryMock.GetUnusedAsync(Arg.Any<List<Guid>>(), command.StudentId).Returns([file]);

        var result = await _handler.Handle(command, default);

        result.IsSuccess.Should().BeTrue();
        await _submissionRepositoryMock.Received(1).AddAsync(
            Arg.Is<Submission>(s => s.Files.Single() == file), Arg.Any<CancellationToken>());
    }
}

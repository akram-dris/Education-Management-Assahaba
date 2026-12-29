using FluentAssertions;
using NSubstitute;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Features.Submissions.Delete;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Errors;
using Xunit;

namespace QuranSchool.UnitTests.Features.Submissions.Delete;

public class DeleteSubmissionCommandHandlerTests
{
    private readonly ISubmissionRepository _submissions = Substitute.For<ISubmissionRepository>();
    private readonly IUserContext _user = Substitute.For<IUserContext>();
    private readonly Submission _submission = Submission.Create(Guid.NewGuid(), Guid.NewGuid(), "Title", "Answer").Value;
    private readonly DeleteSubmissionCommandHandler _handler;

    public DeleteSubmissionCommandHandlerTests()
    {
        _submissions.GetByIdAsync(_submission.Id, Arg.Any<CancellationToken>()).Returns(_submission);
        _handler = new DeleteSubmissionCommandHandler(_submissions, Substitute.For<IAssignmentRepository>(), _user);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenSubmissionNotFound() =>
        (await _handler.Handle(new DeleteSubmissionCommand(Guid.NewGuid()), default))
            .Error.Should().Be(DomainErrors.Submission.NotFound);

    [Fact]
    public async Task Handle_ShouldDelete_WhenTheStudentTakesTheirAnswerBack()
    {
        _user.UserId.Returns(_submission.StudentId);

        (await _handler.Handle(new DeleteSubmissionCommand(_submission.Id), default)).IsSuccess.Should().BeTrue();

        await _submissions.Received(1).DeleteAsync(_submission, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldKeepTheAnswer_WhenItWasGraded()
    {
        _user.UserId.Returns(_submission.StudentId);
        _submission.GradeSubmission(0, null);

        (await _handler.Handle(new DeleteSubmissionCommand(_submission.Id), default))
            .Error.Should().Be(DomainErrors.Submission.AlreadyGraded);

        await _submissions.DidNotReceiveWithAnyArgs().DeleteAsync(default!, default);
    }

    [Fact]
    public async Task Handle_ShouldKeepTheAnswer_WhenItIsOfSomebodyElse()
    {
        _user.UserId.Returns(Guid.NewGuid());

        (await _handler.Handle(new DeleteSubmissionCommand(_submission.Id), default))
            .Error.Should().Be(DomainErrors.User.NotAuthorized);

        await _submissions.DidNotReceiveWithAnyArgs().DeleteAsync(default!, default);
    }
}

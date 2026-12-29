using MediatR;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Submissions.Delete;

public sealed class DeleteSubmissionCommandHandler : IRequestHandler<DeleteSubmissionCommand, Result>
{
    private readonly ISubmissionRepository _submissionRepository;
    private readonly IAssignmentRepository _assignmentRepository;
    private readonly IUserContext _userContext;

    public DeleteSubmissionCommandHandler(
        ISubmissionRepository submissionRepository,
        IAssignmentRepository assignmentRepository,
        IUserContext userContext)
    {
        _submissionRepository = submissionRepository;
        _assignmentRepository = assignmentRepository;
        _userContext = userContext;
    }

    public async Task<Result> Handle(DeleteSubmissionCommand request, CancellationToken cancellationToken)
    {
        var submission = await _submissionRepository.GetByIdAsync(request.SubmissionId, cancellationToken);
        if (submission is null)
        {
            return Result.Failure(DomainErrors.Submission.NotFound);
        }

        if (submission.StudentId == _userContext.UserId)
        {
            // Otherwise a bad grade could be removed by deleting the answer.
            if (submission.Grade is not null)
            {
                return Result.Failure(DomainErrors.Submission.AlreadyGraded);
            }
        }
        else
        {
            var assignment = await _assignmentRepository.GetByIdAsync(submission.AssignmentId, cancellationToken);
            if (assignment?.Allocation is null || !_userContext.CanManage(assignment.Allocation))
            {
                return Result.Failure(DomainErrors.User.NotAuthorized);
            }
        }

        await _submissionRepository.DeleteAsync(submission, cancellationToken);

        return Result.Success();
    }
}

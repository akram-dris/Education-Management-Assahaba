using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Users.UnlinkParent;

public sealed class UnlinkParentCommandHandler : IRequestHandler<UnlinkParentCommand, Result>
{
    private readonly IUserRepository _userRepository;

    public UnlinkParentCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result> Handle(UnlinkParentCommand request, CancellationToken cancellationToken)
    {
        return await _userRepository.RemoveParentStudentLinkAsync(request.ParentId, request.StudentId, cancellationToken)
            ? Result.Success()
            : Result.Failure(DomainErrors.User.NotLinked);
    }
}

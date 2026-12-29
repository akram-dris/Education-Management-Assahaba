using MediatR;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Users.Register;

public sealed class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, Result<Guid>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAgreementRepository _agreements;

    public RegisterUserCommandHandler(
        IUserRepository userRepository, IPasswordHasher passwordHasher, IAgreementRepository agreements)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _agreements = agreements;
    }

    public async Task<Result<Guid>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var existingUser = await _userRepository.GetByUsernameAsync(request.Username, cancellationToken);
        if (existingUser is not null)
        {
            return Result<Guid>.Failure(DomainErrors.User.DuplicateUsername);
        }

        ChildAgreement? agreement = null;
        var fullName = request.FullName;
        if (request.Role == UserRole.Student)
        {
            var found = await FindAgreementAsync(request.AgreementId, cancellationToken);
            if (found.IsFailure)
            {
                return Result<Guid>.Failure(found.Error);
            }

            agreement = found.Value;
            fullName = agreement.ChildName!;
        }

        if (PasswordPolicy.Check(request.Password, request.Username, fullName, request.Role) is { } passwordError)
        {
            return Result<Guid>.Failure(passwordError);
        }

        var userResult = User.Create(
            request.Username,
            _passwordHasher.Hash(request.Password),
            fullName,
            request.Role);

        if (userResult.IsFailure)
        {
            return Result<Guid>.Failure(userResult.Error);
        }

        var user = userResult.Value;

        if (agreement is null)
        {
            await _userRepository.AddAsync(user, cancellationToken);
            return user.Id;
        }

        var link = ParentStudent.Create(agreement.ParentId, user.Id).Value;
        var opened = await _agreements.OpenAccountAsync(user, link, agreement, cancellationToken);
        return opened.IsSuccess ? user.Id : Result<Guid>.Failure(opened.Error);
    }

    /// <summary>A student only gets an account when a parent agreed, and did not take it back.</summary>
    private async Task<Result<ChildAgreement>> FindAgreementAsync(Guid? agreementId, CancellationToken cancellationToken)
    {
        var agreement = agreementId is { } id ? await _agreements.GetAsync(id, cancellationToken) : null;
        if (agreement is null)
        {
            return Result<ChildAgreement>.Failure(DomainErrors.Agreement.Required);
        }

        if (agreement.StudentId is not null)
        {
            return Result<ChildAgreement>.Failure(DomainErrors.Agreement.AccountExists);
        }

        var latest = await _agreements.GetLatestAsync(agreement.Id, cancellationToken);
        var hasParent = await _userRepository.GetByIdAsync(agreement.ParentId, cancellationToken) is not null;
        return latest?.Answer == AgreementAnswer.Agreed && hasParent
            ? agreement
            : Result<ChildAgreement>.Failure(DomainErrors.Agreement.Required);
    }
}

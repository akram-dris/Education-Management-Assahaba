using MediatR;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Features.Auth;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Users;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Profile.ChangePassword;

public sealed class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand, Result<LoginResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILoginAttempts _attempts;
    private readonly IUserContext _userContext;
    private readonly SessionIssuer _sessions;

    public ChangePasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ILoginAttempts attempts,
        IUserContext userContext,
        SessionIssuer sessions)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _attempts = attempts;
        _userContext = userContext;
        _sessions = sessions;
    }

    public async Task<Result<LoginResponse>> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return Result<LoginResponse>.Failure(DomainErrors.User.NotFound);
        }

        // Somebody with a phone that is not theirs must not guess the password here either.
        var address = _userContext.ClientAddress;
        if (!_attempts.TryStart(user.Username, address))
        {
            return Result<LoginResponse>.Failure(DomainErrors.Auth.TooManyAttempts);
        }

        if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            return Result<LoginResponse>.Failure(DomainErrors.User.WrongPassword);
        }

        _attempts.Succeed(user.Username, address);
        if (PasswordPolicy.Check(request.NewPassword, user.Username, user.FullName, user.Role) is { } passwordError)
        {
            return Result<LoginResponse>.Failure(passwordError);
        }

        var result = user.Update(user.FullName, _passwordHasher.Hash(request.NewPassword));
        if (result.IsFailure)
        {
            return Result<LoginResponse>.Failure(result.Error);
        }

        await _userRepository.UpdateAsync(user, cancellationToken);

        return await _sessions.StartAsync(user, request.StaySignedIn, cancellationToken);
    }
}

using MediatR;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Users.Update;

public sealed class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public UpdateUserCommandHandler(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<Result> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return Result.Failure(DomainErrors.User.NotFound);
        }

        // An empty password keeps the current one.
        var newPassword = string.IsNullOrEmpty(request.Password) ? null : request.Password;
        if (newPassword is not null && PasswordPolicy.Check(newPassword, user.Username, request.FullName, user.Role) is { } passwordError)
        {
            return Result.Failure(passwordError);
        }

        var result = user.Update(request.FullName, newPassword is null ? null : _passwordHasher.Hash(newPassword));

        if (result.IsFailure)
        {
            return result;
        }

        user.UpdateContactDetails(
            request.Email ?? user.Email,
            request.PhoneNumber ?? user.PhoneNumber,
            request.Address ?? user.Address);

        await _userRepository.UpdateAsync(user, cancellationToken);

        return Result.Success();
    }
}

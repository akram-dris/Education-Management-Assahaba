using FluentValidation;
using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Auth.Refresh;

public record RefreshSessionCommand(string RefreshToken) : IRequest<Result<LoginResponse>>;

public class RefreshSessionCommandValidator : AbstractValidator<RefreshSessionCommand>
{
    public RefreshSessionCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(200);
    }
}

public sealed class RefreshSessionCommandHandler : IRequestHandler<RefreshSessionCommand, Result<LoginResponse>>
{
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IUserRepository _userRepository;
    private readonly SessionIssuer _sessions;

    public RefreshSessionCommandHandler(
        IRefreshTokenRepository refreshTokens,
        IUserRepository userRepository,
        SessionIssuer sessions)
    {
        _refreshTokens = refreshTokens;
        _userRepository = userRepository;
        _sessions = sessions;
    }

    public async Task<Result<LoginResponse>> Handle(RefreshSessionCommand request, CancellationToken cancellationToken)
    {
        var token = await _refreshTokens.GetAsync(SessionIssuer.Hash(request.RefreshToken), cancellationToken);
        var user = token is null ? null : await _userRepository.GetByIdAsync(token.UserId, cancellationToken);
        if (token is null || user is null || !token.IsValidFor(user))
        {
            return Result<LoginResponse>.Failure(DomainErrors.Auth.SessionEnded);
        }

        token.Extend();
        await _refreshTokens.UpdateAsync(token, cancellationToken);
        return _sessions.Continue(user, request.RefreshToken);
    }
}

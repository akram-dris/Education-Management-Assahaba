using MediatR;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Profile.ChangePassword;

/// <summary>Ends all sessions of the user, and answers with a new one for this device.</summary>
public record ChangePasswordCommand(Guid UserId, string CurrentPassword, string NewPassword, bool StaySignedIn = false)
    : IRequest<Result<LoginResponse>>;

using MediatR;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Auth.Login;

/// <param name="Username">The username.</param>
/// <param name="Password">The password.</param>
/// <param name="StaySignedIn">Whether to answer with a refresh token, for the phone app.</param>
public record LoginCommand(string Username, string Password, bool StaySignedIn = false) : IRequest<Result<LoginResponse>>;

public record LoginResponse(string Token, string Username, string FullName, string Role, string? RefreshToken = null);

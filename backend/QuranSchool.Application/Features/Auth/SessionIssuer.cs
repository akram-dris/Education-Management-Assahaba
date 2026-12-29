using System.Security.Cryptography;
using System.Text;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;

namespace QuranSchool.Application.Features.Auth;

/// <summary>Makes the session that a user gets after proving who they are.</summary>
public sealed class SessionIssuer
{
    private readonly IJwtProvider _jwtProvider;
    private readonly IRefreshTokenRepository _refreshTokens;

    public SessionIssuer(IJwtProvider jwtProvider, IRefreshTokenRepository refreshTokens)
    {
        _jwtProvider = jwtProvider;
        _refreshTokens = refreshTokens;
    }

    /// <summary>Admins never stay logged in: their account can change everything.</summary>
    public async Task<LoginResponse> StartAsync(User user, bool staySignedIn, CancellationToken cancellationToken)
    {
        string? refreshToken = null;
        if (staySignedIn && user.Role != UserRole.Admin)
        {
            refreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            await _refreshTokens.AddAsync(
                new RefreshToken(Hash(refreshToken), user.Id, user.SessionVersion), cancellationToken);
        }

        return Continue(user, refreshToken);
    }

    /// <summary>The refresh token stays the same, so an answer that gets lost on the way logs nobody out.</summary>
    public LoginResponse Continue(User user, string? refreshToken) =>
        new(_jwtProvider.Generate(user), user.Username, user.FullName, user.Role.ToString(), refreshToken);

    /// <summary>The token is long and random, so it needs no slow password hash.</summary>
    public static string Hash(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}

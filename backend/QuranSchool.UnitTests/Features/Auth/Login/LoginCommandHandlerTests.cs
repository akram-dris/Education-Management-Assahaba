using FluentAssertions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Features.Auth;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Domain.Errors;
using QuranSchool.Infrastructure.Authentication;

namespace QuranSchool.UnitTests.Features.Auth.Login;

public class LoginCommandHandlerTests
{
    private readonly IUserRepository _userRepositoryMock;
    private readonly IPasswordHasher _passwordHasherMock;
    private readonly IRefreshTokenRepository _refreshTokensMock = Substitute.For<IRefreshTokenRepository>();
    private readonly IAgreementRepository _agreements = Substitute.For<IAgreementRepository>();
    private readonly LoginAttempts _attempts = new();
    private readonly ILogger<LoginCommandHandler> _logger = Substitute.For<ILogger<LoginCommandHandler>>();
    private readonly LoginCommandHandler _handler;

    public LoginCommandHandlerTests()
    {
        _userRepositoryMock = Substitute.For<IUserRepository>();
        _passwordHasherMock = Substitute.For<IPasswordHasher>();
        var jwtProvider = Substitute.For<IJwtProvider>();
        jwtProvider.Generate(Arg.Any<User>()).Returns("token");
        var userContext = Substitute.For<IUserContext>();
        userContext.ClientAddress.Returns("address");
        _passwordHasherMock.Hash(Arg.Any<string>()).Returns("hash");
        _handler = new LoginCommandHandler(
            _userRepositoryMock, _passwordHasherMock, _attempts, userContext, new SessionIssuer(jwtProvider, _refreshTokensMock),
            _agreements, _logger);
    }

    private IEnumerable<string> Logged() => _logger.ReceivedCalls().Select(call => call.GetArguments()[2]!.ToString()!);

    [Fact]
    public async Task Handle_ShouldLogFailedLogins_WithoutWhatWasTyped()
    {
        var user = User.Create("user", "hash", "User", UserRole.Student).Value;
        _userRepositoryMock.GetByUsernameAsync("user", Arg.Any<CancellationToken>()).Returns(user);

        await _handler.Handle(new LoginCommand("my-secret", "x"), default);
        for (var i = 0; i <= LoginAttempts.MaxPerUserAndAddress; i++)
        {
            await _handler.Handle(new LoginCommand("user", "my-secret"), default);
        }

        Logged().First().Should().Be("Login failed for an unknown username, from address");
        Logged().Should().Contain($"Login failed for {user.Id}, from address");
        Logged().Last().Should().Be("Login blocked after too many wrong passwords, from address");
        Logged().Should().NotContain(line => line.Contains("my-secret"));
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenUserNotFound()
    {
        // Arrange
        var command = new LoginCommand("nonexistent", "password");
        _userRepositoryMock.GetByUsernameAsync(command.Username, Arg.Any<CancellationToken>()).Returns((User?)null);

        // Act
        var result = await _handler.Handle(command, default);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(DomainErrors.Auth.InvalidCredentials);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenPasswordIsIncorrect()
    {
        // Arrange
        var command = new LoginCommand("user", "wrong_password");
        var user = User.Create("user", "correct_hash", "User", UserRole.Student).Value;
        _userRepositoryMock.GetByUsernameAsync(command.Username, Arg.Any<CancellationToken>()).Returns(user);
        _passwordHasherMock.Verify(command.Password, user.PasswordHash).Returns(false);

        // Act
        var result = await _handler.Handle(command, default);

        // Assert
        result.IsFailure.Should().BeTrue();
    }

    [Theory]
    [InlineData("right", "Auth.NoAgreement")]
    [InlineData("wrong", "Auth.InvalidCredentials")]
    public async Task Handle_ShouldOnlyTellABlockedStudentWhy_AfterTheRightPassword(string password, string code)
    {
        var user = User.Create("user", "hash", "User", UserRole.Student).Value;
        _userRepositoryMock.GetByUsernameAsync("user", Arg.Any<CancellationToken>()).Returns(user);
        _passwordHasherMock.Verify("right", "hash").Returns(true);
        _agreements.IsLoginBlockedAsync(user.Id, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _handler.Handle(new LoginCommand("user", password, true), default);

        result.Error.Code.Should().Be(code);
        await _refreshTokensMock.DidNotReceive().AddAsync(Arg.Any<RefreshToken>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(UserRole.Student, true, true)]
    [InlineData(UserRole.Student, false, false)]
    [InlineData(UserRole.Admin, true, false)]
    public async Task Handle_ShouldKeepOnlyPhonesOfOthersThanAdminsLoggedIn(UserRole role, bool asks, bool stays)
    {
        var user = User.Create("user", "hash", "User", role).Value;
        _userRepositoryMock.GetByUsernameAsync("user", Arg.Any<CancellationToken>()).Returns(user);
        _passwordHasherMock.Verify("right", "hash").Returns(true);

        var result = await _handler.Handle(new LoginCommand("user", "right", asks), default);

        (result.Value.RefreshToken is not null).Should().Be(stays);
        // The database never gets the token itself.
        await _refreshTokensMock.DidNotReceive().AddAsync(
            Arg.Is<RefreshToken>(t => t.TokenHash == result.Value.RefreshToken), Arg.Any<CancellationToken>());
    }
}

using System.Net;
using FluentAssertions;
using QuranSchool.Infrastructure.Authentication;
using Xunit;

namespace QuranSchool.UnitTests.Security;

public sealed class LoginAttemptsTests : IDisposable
{
    private readonly LoginAttempts _attempts = new();

    public void Dispose() => _attempts.Dispose();

    [Fact]
    public void TryStart_ShouldStopOnlyThePersonWhoGuesses()
    {
        for (var i = 0; i < LoginAttempts.MaxPerUserAndAddress; i++)
        {
            _attempts.TryStart("amine", "school").Should().BeTrue();
        }

        _attempts.TryStart("amine", "school").Should().BeFalse();
        _attempts.TryStart(" AMINE ", "school").Should().BeFalse();
        _attempts.TryStart("sara", "school").Should().BeTrue();
        _attempts.TryStart("amine", "home").Should().BeTrue();
    }

    [Fact]
    public void TryStart_ShouldStopGuessing_FromManyAddresses()
    {
        var allowed = Enumerable.Range(0, 100).Count(i => _attempts.TryStart("amine", $"address {i}"));
        allowed.Should().Be(LoginAttempts.MaxPerUser);
    }

    [Fact]
    public void TryStart_ShouldStopGuessing_OfManyUsers()
    {
        var allowed = Enumerable.Range(0, 300).Count(i => _attempts.TryStart($"user {i}", "address"));
        allowed.Should().Be(LoginAttempts.MaxPerAddress);
    }

    [Fact]
    public void Succeed_ShouldLetAWholeSchoolLogInFromOneAddress()
    {
        for (var i = 0; i < 2000; i++)
        {
            _attempts.TryStart($"user {i}", "school").Should().BeTrue();
            _attempts.Succeed($"user {i}", "school");
        }
    }

    [Theory]
    [InlineData("::ffff:10.0.0.1", "10.0.0.1")]
    [InlineData("2001:db8:1:2:aaaa::1", "20010DB800010002")]
    [InlineData("2001:db8:1:2:bbbb::2", "20010DB800010002")]
    public void Describe_ShouldBeTheSame_ForOneConnection(string address, string expected) =>
        UserContext.Describe(IPAddress.Parse(address)).Should().Be(expected);
}

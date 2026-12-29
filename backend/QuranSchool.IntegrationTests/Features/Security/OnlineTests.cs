using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuranSchool.API;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Security;

/// <summary>What strangers see when the backend is online.</summary>
public class OnlineTests : FunctionalTest
{
    protected override string EnvironmentName => "Production";
    protected override string? AdminPassword => "a long new password";

    [Theory]
    [InlineData("scalar/v1")]
    [InlineData("openapi/v1.json")]
    public async Task ApiGuide_ShouldBeHidden(string path) =>
        (await HttpClient.GetAsync(path)).StatusCode.Should().Be(HttpStatusCode.NotFound);

    [Fact]
    public async Task Failure_ShouldNotShowDetails()
    {
        var response = await HttpClient.GetAsync("api/errors/test");
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        (await response.Content.ReadAsStringAsync()).Should().NotContain("Test exception");
    }

    /// <summary>Without this setting nothing is logged, and nobody notices.</summary>
    [Fact]
    public void Log_ShouldBeWritten() =>
        ServiceProvider.GetRequiredService<IConfiguration>()["Serilog:WriteTo:0:Name"].Should().Be("Console");

    [Theory]
    [InlineData("", "Host=db;Password=long-and-random")]
    [InlineData("short", "Host=db;Password=long-and-random")]
    [InlineData("your-super-secret-key-at-least-32-characters-long", "Host=db;Password=long-and-random")]
    [InlineData("0123456789012345678901234567890123456789", "Host=db;Password=postgres")]
    [InlineData("0123456789012345678901234567890123456789", "")]
    public void ExampleSettings_ShouldBeRefused(string secret, string connection)
    {
        var check = () => ProductionSettings.Check(Settings(secret, connection));
        check.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void OwnSettings_ShouldBeAccepted() =>
        ProductionSettings.Check(Settings("0123456789012345678901234567890123456789", "Host=db;Password=long-and-random"));

    private static IConfiguration Settings(string secret, string connection) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JWT_SECRET_KEY"] = secret,
            ["DEFAULT_CONNECTION"] = connection
        }).Build();
}

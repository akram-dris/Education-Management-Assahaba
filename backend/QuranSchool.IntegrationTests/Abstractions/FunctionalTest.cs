using Microsoft.AspNetCore.Hosting;
using System.Net.Http.Json;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuranSchool.Application.Features.Users.Register;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace QuranSchool.IntegrationTests.Abstractions;

public abstract class FunctionalTest : IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder()
        .WithImage("postgres:17-alpine")
        .WithDatabase("QuranSchool")
        .WithUsername("postgres")
        .WithPassword("not-the-example")
        .Build();

    protected virtual string? AdminPassword => null;
    protected virtual string EnvironmentName => "Development";

    protected HttpClient HttpClient { get; private set; } = default!;
    protected IServiceProvider ServiceProvider { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        // Disable file watching to avoid inotify exhaustion
        Environment.SetEnvironmentVariable("DOTNET_USE_POLLING_FILE_WATCHER", "1");
        Environment.SetEnvironmentVariable("ASPNETCORE_hostBuilder:reloadConfigOnChange", "false");

        // Environment variables should be provided by the test runner or .env
        await _dbContainer.StartAsync();

        Environment.SetEnvironmentVariable("DEFAULT_CONNECTION", _dbContainer.GetConnectionString());
        Environment.SetEnvironmentVariable("JWT_SECRET_KEY", JwtTestHelper.SecretKey);
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");

        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    foreach (var source in config.Sources.OfType<Microsoft.Extensions.Configuration.Json.JsonConfigurationSource>())
                    {
                        source.ReloadOnChange = false;
                    }

                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["DEFAULT_CONNECTION"] = _dbContainer.GetConnectionString(),
                        ["JWT_SECRET_KEY"] = JwtTestHelper.SecretKey,
                        ["JWT_ISSUER"] = "QuranSchool",
                        ["JWT_AUDIENCE"] = "QuranSchool",
                        ["ADMIN_PASSWORD"] = AdminPassword
                    });
                });

                builder.UseEnvironment(EnvironmentName);

                builder.ConfigureServices(services =>
                {
                    // The controller that fails on purpose exists only in the tests.
                    services.AddControllers().AddApplicationPart(typeof(FunctionalTest).Assembly);

                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<ApplicationDbContext>(options =>
                        options.UseNpgsql(_dbContainer.GetConnectionString()));
                });
            });

        HttpClient = factory.CreateClient();
        ServiceProvider = factory.Services;

        using var scope = ServiceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();
    }

    /// <summary>Registers a student as the logged in admin. A new parent agreed first.</summary>
    protected async Task<HttpResponseMessage> RegisterStudentAsync(string username, string password, string fullName)
    {
        Guid agreementId;
        using (var scope = ServiceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var parent = User.Create($"parent-of-{username}", "none", "Parent Sample", UserRole.Parent).Value;
            var child = ChildAgreement.ForNewChild(parent.Id, fullName);
            context.AddRange(
                parent, child,
                new AgreementDecision(child.Id, parent.Id, AgreementAnswer.Agreed, AgreementText.CurrentVersion, "en"));
            await context.SaveChangesAsync();
            agreementId = child.Id;
        }

        return await HttpClient.PostAsJsonAsync(
            "api/users/register", new RegisterUserCommand(username, password, fullName, UserRole.Student, agreementId));
    }

    public async Task DisposeAsync()
    {
        await _dbContainer.StopAsync();
    }
}

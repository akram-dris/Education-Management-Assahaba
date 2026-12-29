using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using QuranSchool.Infrastructure.Authentication;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Persistence;

public class DbInitializerTests : BaseIntegrationTest
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public async Task Online_ShouldNeverHaveTheDevelopmentPassword()
    {
        await DbContext.Database.EnsureDeletedAsync();
        foreach (var weak in new[] { null, "", "admin123" })
        {
            await SeedOnline(weak).Should().ThrowAsync<InvalidOperationException>().WithMessage("*ADMIN_PASSWORD*");
        }

        // A database that comes from a developer's computer.
        await DbInitializer.SeedAsync(DbContext, _hasher, true, null);
        (await AdminHasAsync("admin123")).Should().BeTrue();
        await SeedOnline(null).Should().ThrowAsync<InvalidOperationException>();

        await SeedOnline("a long new password")();
        (await AdminHasAsync("admin123")).Should().BeFalse();
        (await AdminHasAsync("a long new password")).Should().BeTrue();

        // The admin changed it since: a restart keeps it.
        await SeedOnline("another long password")();
        (await AdminHasAsync("a long new password")).Should().BeTrue();
    }

    private Func<Task> SeedOnline(string? password) => () => DbInitializer.SeedAsync(DbContext, _hasher, false, password);

    private async Task<bool> AdminHasAsync(string password) =>
        _hasher.Verify(password, (await DbContext.Users.SingleAsync()).PasswordHash);
}

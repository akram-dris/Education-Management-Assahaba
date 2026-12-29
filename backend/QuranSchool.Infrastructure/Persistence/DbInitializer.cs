using Microsoft.EntityFrameworkCore;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Features.Users;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;

namespace QuranSchool.Infrastructure.Persistence;

public static class DbInitializer
{
    /// <summary>For development only: anyone can read it in the code.</summary>
    public const string DevelopmentPassword = "admin123";
    private const string AdminUsername = "admin";

    /// <summary>
    /// Updates the database and makes sure there is an admin. Online, the first admin needs
    /// <paramref name="adminPassword"/>, and the development password is replaced if it is still in use.
    /// </summary>
    public static async Task SeedAsync(
        ApplicationDbContext context,
        IPasswordHasher passwordHasher,
        bool isDevelopment,
        string? adminPassword)
    {
        await context.Database.MigrateAsync();

        var admins = await context.Users.Where(u => u.Role == UserRole.Admin).ToListAsync();
        if (isDevelopment)
        {
            if (admins.Count == 0)
            {
                await AddAdminAsync(context, passwordHasher.Hash(adminPassword ?? DevelopmentPassword));
            }

            return;
        }

        var unsafeAdmins = admins.Where(a => passwordHasher.Verify(DevelopmentPassword, a.PasswordHash)).ToList();
        if (admins.Count > 0 && unsafeAdmins.Count == 0)
        {
            return;
        }

        if (adminPassword is null || adminPassword.Length < PasswordPolicy.MinAdminLength)
        {
            throw new InvalidOperationException(
                $"Set ADMIN_PASSWORD to a new password of at least {PasswordPolicy.MinAdminLength} characters for the admin account.");
        }

        if (admins.Count == 0)
        {
            await AddAdminAsync(context, passwordHasher.Hash(adminPassword));
            return;
        }

        foreach (var admin in unsafeAdmins)
        {
            admin.Update(admin.FullName, passwordHasher.Hash(adminPassword));
        }

        await context.SaveChangesAsync();
    }

    private static async Task AddAdminAsync(ApplicationDbContext context, string passwordHash)
    {
        await context.Users.AddAsync(
            User.Create(AdminUsername, passwordHash, "System Administrator", UserRole.Admin).Value);
        await context.SaveChangesAsync();
    }
}

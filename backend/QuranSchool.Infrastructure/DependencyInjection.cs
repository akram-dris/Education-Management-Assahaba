using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Infrastructure.Authentication;
using QuranSchool.Infrastructure.Erasure;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

using QuranSchool.Application.Abstractions.Storage;
using QuranSchool.Infrastructure.Storage;

namespace QuranSchool.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext, UserContext>();
        services.AddMemoryCache();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(configuration["DEFAULT_CONNECTION"]));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IClassRepository, ClassRepository>();
        services.AddScoped<ISubjectRepository, SubjectRepository>();
        services.AddScoped<IAllocationRepository, AllocationRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<IAssignmentRepository, AssignmentRepository>();
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<IStoredFileRepository, StoredFileRepository>();
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<ILessonRepository, LessonRepository>();
        services.AddScoped<INewsRepository, NewsRepository>();
        services.AddScoped<IAgreementRepository, AgreementRepository>();
        services.AddScoped<IAdminReadRepository, AdminReadRepository>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<StudentEraser>();
        services.AddHostedService<StudentEraserService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddSingleton<ILoginAttempts, LoginAttempts>();
        services.AddSingleton<IJwtProvider, JwtProvider>();

        services.Configure<JwtOptions>(options => 
        {
            options.Issuer = configuration["JWT_ISSUER"] ?? string.Empty;
            options.Audience = configuration["JWT_AUDIENCE"] ?? string.Empty;
            options.SecretKey = configuration["JWT_SECRET_KEY"] ?? string.Empty;
        });

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Events = new JwtBearerEvents { OnTokenValidated = RefuseEndedSessionAsync };
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["JWT_ISSUER"],
                    ValidAudience = configuration["JWT_AUDIENCE"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(configuration["JWT_SECRET_KEY"] ?? string.Empty))
                };
            });

        services.AddAuthorization();

        return services;
    }

    /// <summary>A token stays readable for hours, but not after the account was deleted or the password changed.</summary>
    private static async Task RefuseEndedSessionAsync(TokenValidatedContext context)
    {
        var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
        if (!Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !int.TryParse(context.Principal.FindFirstValue(JwtProvider.SessionVersionClaim), out var version) ||
            await users.GetSessionVersionAsync(userId, context.HttpContext.RequestAborted) != version)
        {
            context.Fail("The session has ended.");
        }
    }
}

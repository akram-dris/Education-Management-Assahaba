using QuranSchool.Infrastructure;
using QuranSchool.Application;
using Scalar.AspNetCore;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.Application.Abstractions.Authentication;

using QuranSchool.API;
using QuranSchool.API.Middleware;
using QuranSchool.Infrastructure.Authentication;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Serilog;

DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    ProductionSettings.Check(builder.Configuration);
}

builder.Host.UseSerilog((context, loggerConfig) => 
    loggerConfig.ReadFrom.Configuration(context.Configuration));

// Add services to the container.
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration["DEFAULT_CONNECTION"]!);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Each user has their own limit, so a busy user does not block the others. Requests without a login are counted
    // per address, and everyone at the school can share one. Guessing passwords is stopped by LoginAttempts.
    options.AddPolicy("fixed", context => LimitPerUser(context, perUser: 60, perAddress: 100));
    options.AddPolicy("files", context => LimitPerUser(context, perUser: 120, perAddress: 100));
});

static RateLimitPartition<string> LimitPerUser(HttpContext context, int perUser, int perAddress)
{
    var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
    return RateLimitPartition.GetFixedWindowLimiter(
        userId ?? $"address:{UserContext.Describe(context.Connection.RemoteIpAddress)}",
        _ => new FixedWindowRateLimiterOptions
        {
            Window = TimeSpan.FromSeconds(10),
            PermitLimit = userId is null ? perAddress : perUser,
            QueueLimit = 2,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
        });
}

if (builder.Configuration.GetValue<bool>("BEHIND_PROXY"))
{
    // Without this, every visitor has the address of the web entrance. Only for a backend that nothing else can reach,
    // because the address is taken from whoever sends the request.
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = "Quran School API";
        document.Info.Version = "v1";
        document.Info.Description = "API for managing Quran School academic activities.";
        return Task.CompletedTask;
    });
});

var app = builder.Build();

if (app.Configuration.GetValue<bool>("BEHIND_PROXY"))
{
    app.UseForwardedHeaders();
}

app.MapHealthChecks("/health");

// Seed database
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    await DbInitializer.SeedAsync(
        context, hasher, app.Environment.IsDevelopment(), app.Configuration["ADMIN_PASSWORD"]);
}

// Configure the HTTP request pipeline.
app.UseSerilogRequestLogging();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "Quran School API";
        options.DefaultHttpClient = new(ScalarTarget.CSharp, ScalarClient.HttpClient);
        options.CustomCss = "";
    });
}

app.UseHttpsRedirection();

app.UseAuthentication();
// After the authentication, because the limit is per user.
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public partial class Program { }

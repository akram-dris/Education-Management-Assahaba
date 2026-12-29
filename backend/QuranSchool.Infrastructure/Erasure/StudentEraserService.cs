using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace QuranSchool.Infrastructure.Erasure;

/// <summary>Runs the <see cref="StudentEraser"/> when the server starts, and then every hour.</summary>
public class StudentEraserService(IServiceScopeFactory scopes, ILogger<StudentEraserService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<StudentEraser>().EraseAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The database can be away for a moment. An error here would stop the whole server.
                logger.LogError(exception, "Could not look for students to erase");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}

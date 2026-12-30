using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace TaskBoard.Server.Data;

/// <summary>
/// Waits for the database, brings its schema up to date and seeds it, all before the server takes requests.
/// </summary>
public sealed class DatabaseStartup(
    IServiceScopeFactory scopes,
    IHostEnvironment environment,
    ILogger<DatabaseStartup> logger) : IHostedService
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(1);

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.MigrateAsync(cancellationToken);
                if (environment.IsDevelopment())
                {
                    await ActivatorUtilities.CreateInstance<SeedData>(scope.ServiceProvider).SeedIfEmpty(cancellationToken);
                }

                return;
            }
            catch (Exception exception) when (IsUnavailable(exception))
            {
                logger.LogWarning("Waiting for the database: {Reason}", exception.Message);
                await Task.Delay(Pause, cancellationToken);
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>True when the database could not be reached, as opposed to refusing what it was asked.</summary>
    public static bool IsUnavailable(Exception? exception)
    {
        for (; exception is not null; exception = exception.InnerException)
        {
            if (exception is NpgsqlException { IsTransient: true } or TimeoutException
                or PostgresException { SqlState: "57P01" or "57P02" or "57P03" })
            {
                return true;
            }
        }

        return false;
    }
}

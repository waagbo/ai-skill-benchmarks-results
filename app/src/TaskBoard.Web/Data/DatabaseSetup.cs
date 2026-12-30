using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace TaskBoard.Web.Data;

/// <summary>Development only: brings the database up to date and seeds it when it is empty.</summary>
public static class DatabaseSetup
{
    public static async Task MigrateAndSeedAsync(IServiceProvider services, CancellationToken cancellation)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseSetup));
        while (true)
        {
            try
            {
                await using var scope = services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.MigrateAsync(cancellation);
                await SeedData.SeedIfEmptyAsync(
                    db,
                    scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(),
                    scope.ServiceProvider.GetRequiredService<TimeProvider>(),
                    cancellation);
                return;
            }
            catch (Exception exception) when (exception is NpgsqlException { IsTransient: true }
                || exception.InnerException is NpgsqlException { IsTransient: true })
            {
                logger.LogWarning(exception, "The database does not answer yet. Trying again.");
                await Task.Delay(TimeSpan.FromSeconds(2), cancellation);
            }
        }
    }
}

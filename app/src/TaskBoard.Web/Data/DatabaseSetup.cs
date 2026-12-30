using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace TaskBoard.Web.Data;

/// <summary>Development only: brings the database up to date and seeds it.</summary>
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
                await CreateIfMissingAsync(db, cancellation);

                // Two servers that start at once must take turns. The lock ends with the connection, at the latest.
                await db.Database.OpenConnectionAsync(cancellation);
                await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_lock(20261228)", cancellation);
                try
                {
                    await db.Database.MigrateAsync(cancellation);
                    await SeedData.SeedAsync(
                        db,
                        scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(),
                        scope.ServiceProvider.GetRequiredService<TimeProvider>(),
                        cancellation);
                }
                finally
                {
                    await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_unlock(20261228)", CancellationToken.None);
                }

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

    private static async Task CreateIfMissingAsync(AppDbContext db, CancellationToken cancellation)
    {
        var creator = db.GetService<IRelationalDatabaseCreator>();
        if (await creator.ExistsAsync(cancellation))
        {
            return;
        }

        try
        {
            await creator.CreateAsync(cancellation);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.DuplicateDatabase)
        {
            // Another server made it just now.
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Data.Seeding;

namespace TaskBoard.Data;

public static class DatabaseInitializer
{
    /// <summary>Applies pending migrations and, if asked to, seeds an empty database.</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, bool seedDevelopmentData)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskBoardDbContext>();

        await db.Database.MigrateAsync();

        if (seedDevelopmentData)
        {
            await DevelopmentSeed.SeedAsync(db, DateOnly.FromDateTime(DateTime.Today));
        }
    }
}

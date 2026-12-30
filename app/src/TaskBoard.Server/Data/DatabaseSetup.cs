using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Data;

public static class DatabaseSetup
{
    public static void AddAppDatabase(this WebApplicationBuilder builder) =>
        // Without automatic retries, endpoints can open transactions directly.
        builder.AddNpgsqlDbContext<AppDbContext>("taskboard", settings => settings.DisableRetry = true);

    /// <summary>Applies migrations and, in Development, seeds an empty database.</summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await database.Database.MigrateAsync();

        if (!app.Environment.IsDevelopment() || await database.Users.AnyAsync())
        {
            return;
        }

        await using var transaction = await database.Database.BeginTransactionAsync();
        foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>().OrderBy(seeder => seeder.Order))
        {
            await seeder.SeedAsync(CancellationToken.None);
            await database.SaveChangesAsync();
        }

        await transaction.CommitAsync();
    }
}

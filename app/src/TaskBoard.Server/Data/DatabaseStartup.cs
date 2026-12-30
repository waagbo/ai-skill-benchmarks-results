using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data.Seed;

namespace TaskBoard.Server.Data;

public static class DatabaseStartup
{
    /// <summary>
    /// Applies the migrations and, in Development, seeds an empty database and adds Dave to one that lacks them.
    /// </summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        if (app.Environment.IsDevelopment())
        {
            await Seeder.SeedIfEmptyAsync(scope.ServiceProvider);
            await DaveSeed.AddIfMissingAsync(scope.ServiceProvider);
        }
    }
}

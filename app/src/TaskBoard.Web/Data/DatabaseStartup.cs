using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Web.Data;

internal static class DatabaseStartup
{
    /// <summary>Applies migrations, and seeds an empty database in Development only.</summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        await db.Database.MigrateAsync();

        if (app.Environment.IsDevelopment())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
            await DevelopmentSeed.SeedIfEmptyAsync(db, users, time);
        }
    }
}

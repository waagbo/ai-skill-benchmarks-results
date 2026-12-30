using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Web.Data;

internal static class DatabaseStartup
{
    /// <summary>Applies migrations and, in Development only, seeds an empty database.</summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app, CancellationToken ct = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        await db.Database.MigrateAsync(ct);

        if (app.Environment.IsDevelopment() && !await db.Users.AnyAsync(ct))
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
            await DevelopmentSeed.SeedAsync(db, users, clock, ct);
        }
    }
}

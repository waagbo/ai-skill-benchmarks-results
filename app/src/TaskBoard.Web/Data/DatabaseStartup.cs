using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data.Seed;

namespace TaskBoard.Web.Data;

internal static class DatabaseStartup
{
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        var cancellationToken = app.Lifetime.ApplicationStopping;

        await db.Database.MigrateAsync(cancellationToken);

        if (app.Environment.IsDevelopment())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
            await DevelopmentSeed.SeedAsync(db, users, time, cancellationToken);
        }
    }
}

using System.Data.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data;

public static class DatabaseSetup
{
    /// <summary>Applies the migrations and, in Development, seeds an empty database. Waits for the database.</summary>
    public static async Task Run(WebApplication app)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var scope = app.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<BoardDb>();
                await db.Database.MigrateAsync();
                if (app.Environment.IsDevelopment())
                    await Seed.Run(db, scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>());
                return;
            }
            catch (Exception e) when (e is DbException or TimeoutException || e.InnerException is DbException)
            {
                app.Logger.LogWarning(e, "The database is not ready (attempt {Attempt}). Trying again.", attempt);
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }
    }
}

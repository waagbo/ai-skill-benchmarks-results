using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data.Entities;

namespace TaskBoard.Web.Data;

public static class DatabaseSetup
{
    /// <summary>Applies the migrations and, if the database is empty, inserts the seed data.</summary>
    public static async Task SetUpDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        await db.Database.MigrateAsync();

        // All or nothing, so that an interrupted first start does not leave a half-seeded database.
        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync();
            if (!await db.Users.AnyAsync())
            {
                var today = DateOnly.FromDateTime(scope.ServiceProvider.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);
                await SeedData.InsertAsync(db, users, today);
                await transaction.CommitAsync();
            }
        });
    }
}

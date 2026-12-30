using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Web.Data;

public static class DatabaseInitialiser
{
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, bool seed)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();

        if (seed && !await db.Users.AnyAsync())
        {
            // All or nothing: a partly seeded database would never be completed.
            await using var transaction = await db.Database.BeginTransactionAsync();
            await SeedData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(), DateOnly.FromDateTime(DateTime.Now));
            await transaction.CommitAsync();
        }
    }
}

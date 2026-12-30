using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data.Seeding;

namespace TaskBoard.Web.Data;

public static class Database
{
    public static void AddDatabase(this IHostApplicationBuilder builder) =>
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(builder.Configuration.GetConnectionString("taskboard")));

    /// <summary>Applies migrations and, in Development, seeds an empty database.</summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await database.Database.MigrateAsync();

        if (app.Environment.IsDevelopment())
        {
            await Seeder.SeedAsync(scope.ServiceProvider);
        }
    }
}

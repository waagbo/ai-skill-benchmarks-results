using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data;

public static class DatabaseSetup
{
    public static void AddDatabase(this WebApplicationBuilder builder)
    {
        // Retries are off so that code can open its own transactions (Database.BeginTransactionAsync).
        builder.AddNpgsqlDbContext<AppDbContext>("taskboard", settings => settings.DisableRetry = true);
        builder.Services.AddIdentityCore<User>(options => options.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager();
    }

    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        if (app.Environment.IsDevelopment())
        {
            await DevelopmentSeed.RunAsync(scope.ServiceProvider);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Features.Auth;

namespace TaskBoard.Server.Data;

public static class DatabaseSetup
{
    /// <summary>Applies the migrations and, in Development, seeds an empty database.</summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        if (app.Environment.IsDevelopment())
            await DevelopmentSeed.RunAsync(services);
    }
}

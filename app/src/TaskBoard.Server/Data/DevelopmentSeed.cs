using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Features.Auth;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Features.Labels;

namespace TaskBoard.Server.Data;

/// <summary>
/// The seed data of TASK.md. It runs once, on a database without Users, in one transaction.
/// A feature adds its own seed class and calls it from here.
/// </summary>
public static class DevelopmentSeed
{
    public static async Task RunAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        if (await db.Users.AnyAsync())
            return;

        await using var transaction = await db.Database.BeginTransactionAsync();
        await UserSeed.RunAsync(services);
        await BoardSeed.RunAsync(services);
        await LabelSeed.RunAsync(services);
        await DueDateSeed.RunAsync(services);
        await ChecklistSeed.RunAsync(services);
        await AssigneeSeed.RunAsync(services);
        await transaction.CommitAsync();
    }
}

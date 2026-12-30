using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data.Seed;

public static class Seeder
{
    /// <summary>
    /// Seeds an empty database, which is one with no Users. One that has data gets no more than <see cref="DaveSeed"/>
    /// gives it.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var steps = await db.Users.AnyAsync() ? [new DaveSeed()] : AllSteps();

        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var step in steps)
        {
            await step.SeedAsync(services);
            await db.SaveChangesAsync();
        }

        await transaction.CommitAsync();
    }

    private static ISeedStep[] AllSteps() =>
    [
        .. typeof(Seeder).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(ISeedStep)))
            .Select(type => (ISeedStep)Activator.CreateInstance(type)!)
            .OrderBy(step => step.Order),
    ];
}

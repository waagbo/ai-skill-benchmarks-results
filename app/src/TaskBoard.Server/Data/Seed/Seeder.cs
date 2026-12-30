using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data.Seed;

public static class Seeder
{
    /// <summary>The database counts as empty when it has no Users.</summary>
    public static async Task SeedIfEmptyAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        if (await db.Users.AnyAsync())
            return;

        await using var transaction = await db.Database.BeginTransactionAsync();
        var steps = typeof(Seeder).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(ISeedStep)))
            .Select(type => (ISeedStep)Activator.CreateInstance(type)!)
            .OrderBy(step => step.Order);

        foreach (var step in steps)
        {
            await step.SeedAsync(services);
            await db.SaveChangesAsync();
        }

        await transaction.CommitAsync();
    }
}

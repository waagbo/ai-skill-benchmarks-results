using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Web.Data.Seeding;

/// <summary>
/// One feature's seed data, registered by its <c>IFeature</c> as a scoped <see cref="ISeedStep"/>.
/// Steps run in <see cref="Order"/> and save their own changes, so a later step can query what an earlier one added.
/// </summary>
public interface ISeedStep
{
    int Order { get; }

    Task SeedAsync();
}

public static class Seeder
{
    /// <summary>Runs all steps in one transaction, and only against a database that has no Users.</summary>
    public static async Task SeedAsync(IServiceProvider services)
    {
        var database = services.GetRequiredService<AppDbContext>();
        if (await database.Users.AnyAsync())
        {
            return;
        }

        await using var transaction = await database.Database.BeginTransactionAsync();
        foreach (var step in services.GetServices<ISeedStep>().OrderBy(step => step.Order))
        {
            await step.SeedAsync();
        }

        await transaction.CommitAsync();
    }
}

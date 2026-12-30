namespace TaskBoard.Server.Data.Seed;

/// <summary>
/// One part of the seed data, one file each. Implementations are found automatically and run in
/// <see cref="Order"/>, all in one transaction. A later step looks up what an earlier one added.
/// </summary>
public interface ISeedStep
{
    int Order { get; }

    Task SeedAsync(IServiceProvider services);
}

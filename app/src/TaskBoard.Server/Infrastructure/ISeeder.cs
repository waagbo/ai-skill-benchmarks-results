namespace TaskBoard.Server.Infrastructure;

/// <summary>
/// One feature's share of the Development seed data in TASK.md. All seeders run in <see cref="Order"/>, in one
/// transaction, and only when the database is empty.
/// </summary>
public interface ISeeder
{
    /// <summary>Users are 0. Later data uses a higher number than what it depends on: Boards 10, Lists 20, Labels 30, Cards 40.</summary>
    int Order { get; }

    Task SeedAsync(CancellationToken cancellationToken);
}

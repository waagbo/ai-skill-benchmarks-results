using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Lists;

public sealed class ListSeeder(AppDbContext database) : ISeeder
{
    // The ids of the seeded Lists, for the seeder that puts Cards on them.
    public static readonly Guid BacklogId = new("3b0e6a10-6d1c-4f55-8a2e-91c4d7a50001");
    public static readonly Guid InProgressId = new("3b0e6a10-6d1c-4f55-8a2e-91c4d7a50002");
    public static readonly Guid ReviewId = new("3b0e6a10-6d1c-4f55-8a2e-91c4d7a50003");
    public static readonly Guid DoneId = new("3b0e6a10-6d1c-4f55-8a2e-91c4d7a50004");

    public int Order => 20;

    public Task SeedAsync(CancellationToken cancellationToken)
    {
        (Guid Id, string Name)[] lists = [(BacklogId, "Backlog"), (InProgressId, "In progress"), (ReviewId, "Review"), (DoneId, "Done")];
        database.Lists.AddRange(lists.Select((list, position) =>
            new BoardList { Id = list.Id, BoardId = BoardSeeder.WebsiteRelaunchId, Name = list.Name, Position = position }));
        return Task.CompletedTask;
    }
}

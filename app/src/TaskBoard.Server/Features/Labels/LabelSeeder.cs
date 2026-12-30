using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Labels;

public sealed class LabelSeeder(AppDbContext database) : ISeeder
{
    public int Order => 30;

    public Task SeedAsync(CancellationToken cancellationToken)
    {
        database.Labels.AddRange(DefaultLabels.For(BoardSeeder.WebsiteRelaunchId));
        return Task.CompletedTask;
    }
}

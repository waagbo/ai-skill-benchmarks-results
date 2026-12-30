using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Server.Data;

namespace TaskBoard.IntegrationTests;

public sealed class SeedTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_empty_database_gets_the_board_from_the_task_description()
    {
        await using var app = new TestApp(postgres);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var board = await db.Boards
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Labels).ThenInclude(x => x.Label)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Checklist)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
            .AsSplitQuery()
            .SingleAsync(Ct);

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(["Alice Berg", "Bob Lind"], board.Members.Select(m => m.User.Name).Order());
        Assert.Equal("Alice Berg", board.Members.Single(m => m.UserId == board.OwnerId).User.Name);

        var today = DateOnly.FromDateTime(DateTime.Now);
        var rows = board.Lists.OrderBy(l => l.Position).SelectMany(l => l.Cards.OrderBy(c => c.Position).Select(c => string.Join('|',
            l.Name,
            c.Title,
            string.Join(",", c.Labels.OrderBy(x => x.Position).Select(x => x.Label.Name)),
            c.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString() : "",
            c.Checklist.Count > 0 ? $"{c.Checklist.Count(i => i.Done)}/{c.Checklist.Count}" : "",
            string.Join(",", c.Assignees.Select(x => x.Name.Split(' ')[0]).Order()))));

        Assert.Equal(
            [
                "Backlog|Write the redirect map|Content|||",
                "Backlog|Choose an analytics tool|Research|14||Bob",
                "Backlog|Collect customer quotes|Content,Marketing||0/4|",
                "In progress|Design the pricing page|Design|2|3/5|Alice",
                "In progress|Move the blog to the new CMS|Development,Content|-1|6/9|Alice,Bob",
                "Review|Accessibility audit|Design,Research|1|4/4|Bob",
                "Review|Contact form with spam filter|Development|||Alice",
                "Done|Set up the staging environment|Development||3/3|Bob",
            ],
            rows);
    }

    [Fact]
    public async Task A_second_start_adds_nothing()
    {
        var connectionString = postgres.NewDatabase();
        await using (var first = new TestApp(connectionString))
            first.CreateClient().Dispose();

        await using var second = new TestApp(connectionString);
        await using var scope = second.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal(3, await db.Users.CountAsync(Ct));
        Assert.Equal(1, await db.Boards.CountAsync(Ct));
        Assert.Equal(8, await db.Cards.CountAsync(Ct));
    }
}

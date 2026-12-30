using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public class StartupTests(PostgresFixture postgres) : ApiTest(postgres)
{
    private readonly PostgresFixture server = postgres;

    [Fact]
    public async Task The_seed_data_is_the_table_in_the_task()
    {
        var board = Seeded;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var labels = board.Labels.ToDictionary(l => l.Id, l => l.Name);
        var people = board.Members.ToDictionary(m => m.UserId, m => m.Name.Split(' ')[0]);

        var rows = board.Lists.SelectMany(list => list.Cards.Select(card => string.Join(" | ",
            list.Name,
            card.Title,
            string.Join(", ", card.LabelIds.Select(id => labels[id])),
            card.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString("+0;-0;0") : "",
            card.ChecklistTotal > 0 ? $"{card.ChecklistDone} of {card.ChecklistTotal}" : "",
            string.Join(", ", card.AssigneeIds.Select(id => people[id])))));

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(["Alice Berg:Owner", "Bob Lind:Member"], board.Members.Select(m => $"{m.Name}:{m.Role}"));
        Assert.Equal(
            [
                "Backlog | Write the redirect map | Content |  |  | ",
                "Backlog | Choose an analytics tool | Research | +14 |  | Bob",
                "Backlog | Collect customer quotes | Content, Marketing |  | 0 of 4 | ",
                "In progress | Design the pricing page | Design | +2 | 3 of 5 | Alice",
                "In progress | Move the blog to the new CMS | Development, Content | -1 | 6 of 9 | Alice, Bob",
                "Review | Accessibility audit | Design, Research | +1 | 4 of 4 | Bob",
                "Review | Contact form with spam filter | Development |  |  | Alice",
                "Done | Set up the staging environment | Development |  | 3 of 3 | Bob",
            ],
            rows);

        var carol = await App.SignedInAs(App.Carol);
        Assert.Empty((await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", Cancel))!);
    }

    [Fact]
    public async Task Changes_survive_a_restart_and_the_data_is_seeded_only_once()
    {
        await Expect(HttpStatusCode.NoContent,
            Alice.PostAsJsonAsync($"{BoardUrl}/lists", new CreateListRequest("Kept"), Cancel));
        await App.DisposeAsync();

        await using var restarted = new App(Database);
        var alice = await restarted.SignedInAs(App.Alice);

        var boards = await alice.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", Cancel);
        var board = await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{Assert.Single(boards!).Id}", Cancel);
        Assert.Equal("Kept", board!.Lists[^1].Name);
        Assert.Equal(8, board.Lists.Sum(l => l.Cards.Count));
    }

    [Fact]
    public async Task Outside_development_nothing_is_seeded()
    {
        await using var production = new App(server.NewDatabase(), "Production");

        await Expect(HttpStatusCode.Unauthorized, production.Anonymous().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(App.Alice, DevelopmentSeed.Password), Cancel));
        using var scope = production.Services.CreateScope();
        Assert.Empty(scope.ServiceProvider.GetRequiredService<AppDbContext>().Users);
    }
}

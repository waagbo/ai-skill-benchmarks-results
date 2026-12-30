using System.Net;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

public class BoardTests(Postgres postgres)
{
    [Fact]
    public async Task The_seeded_board_holds_the_data_of_the_task()
    {
        await using var seeded = await Seeded.Start(postgres);

        var board = await seeded.Board();

        Assert.Equal("Website relaunch", board.Name);
        Assert.True(board.IsOwner);
        Assert.Equal(["Alice Berg*", "Bob Lind"], board.Members.Select(m => m.Name + (m.IsOwner ? "*" : "")));
        Assert.Equal(["Content", "Design", "Development", "Marketing", "Research"], board.Labels.Select(l => l.Name));
        Assert.Equal(5, board.Labels.Select(l => l.Color).Distinct().Count());

        var today = DateOnly.FromDateTime(DateTime.Now);
        string Row(ListDto list, CardSummaryDto card) => string.Join("|",
            list.Name,
            card.Title,
            string.Join(",", card.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name)),
            card.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString("+0;-0") : "",
            card.ChecklistTotal > 0 ? $"{card.ChecklistDone}/{card.ChecklistTotal}" : "",
            string.Join(",", card.AssigneeIds.Select(id => board.Members.Single(m => m.Id == id).Name.Split(' ')[0])));

        Assert.Equal(
            [
                "Backlog|Write the redirect map|Content|||",
                "Backlog|Choose an analytics tool|Research|+14||Bob",
                "Backlog|Collect customer quotes|Content,Marketing||0/4|",
                "In progress|Design the pricing page|Design|+2|3/5|Alice",
                "In progress|Move the blog to the new CMS|Development,Content|-1|6/9|Alice,Bob",
                "Review|Accessibility audit|Design,Research|+1|4/4|Bob",
                "Review|Contact form with spam filter|Development|||Alice",
                "Done|Set up the staging environment|Development||3/3|Bob",
            ],
            board.Lists.SelectMany(list => list.Cards.Select(card => Row(list, card))));

        var pricing = await seeded.Open("Design the pricing page");
        Assert.Equal("Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.", pricing.Description);
        Assert.Equal(
            ["x Compare three layouts", "x Agree on the plan names", "x Draw the desktop version", "- Draw the tablet version", "- Review with sales"],
            pricing.Checklist.Select(i => (i.Done ? "x " : "- ") + i.Text));
    }

    [Fact]
    public async Task A_restart_does_not_seed_again()
    {
        var database = postgres.NewDatabase();
        await using (var first = new TestApp(database))
        {
            await first.SignedIn();
        }

        await using var second = new TestApp(database);
        var alice = await second.SignedIn();

        Assert.Single(await alice.Get("/api/boards").Read<List<BoardSummaryDto>>());
    }

    [Fact]
    public async Task The_overview_shows_the_boards_you_are_a_member_of_sorted_by_name()
    {
        await using var seeded = await Seeded.Start(postgres);
        await seeded.Alice.Post("/api/boards", new NameRequest("zebra")).Read<BoardSummaryDto>();
        await seeded.Alice.Post("/api/boards", new NameRequest("Apple")).Read<BoardSummaryDto>();

        var mine = await seeded.Alice.Get("/api/boards").Read<List<BoardSummaryDto>>();
        var bobs = await (await seeded.App.SignedIn("bob")).Get("/api/boards").Read<List<BoardSummaryDto>>();
        var carols = await (await seeded.App.SignedIn("carol")).Get("/api/boards").Read<List<BoardSummaryDto>>();

        Assert.Equal(["Apple", "Website relaunch", "zebra"], mine.Select(b => b.Name));
        Assert.Equal(["Website relaunch"], bobs.Select(b => b.Name));
        Assert.Empty(carols);
    }

    [Fact]
    public async Task A_new_board_belongs_to_its_creator_and_has_no_lists_or_labels()
    {
        await using var seeded = await Seeded.Start(postgres);
        var carol = await seeded.App.SignedIn("carol");

        var created = await carol.Post("/api/boards", new NameRequest("  Garden  ")).Read<BoardSummaryDto>();
        var board = await carol.Get($"/api/boards/{created.Id}").Read<BoardDto>();

        Assert.Equal("Garden", board.Name);
        Assert.True(board.IsOwner);
        Assert.Equal("Carol Dahl", Assert.Single(board.Members).Name);
        Assert.Empty(board.Lists);
        Assert.Empty(board.Labels);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("x101")]
    public async Task A_board_name_cannot_be_blank_or_longer_than_100_characters(string? name)
    {
        await using var seeded = await Seeded.Start(postgres);

        await seeded.Alice.Post("/api/boards", new NameRequest(name == "x101" ? new string('x', 101) : name!))
            .Refused(HttpStatusCode.BadRequest);

        Assert.Single(await seeded.Alice.Get("/api/boards").Read<List<BoardSummaryDto>>());
    }

    [Fact]
    public async Task A_name_of_exactly_100_characters_is_accepted_around_spaces()
    {
        await using var seeded = await Seeded.Start(postgres);

        var board = await seeded.Alice.Post("/api/boards", new NameRequest($" {new string('x', 100)} ")).Read<BoardSummaryDto>();

        Assert.Equal(100, board.Name.Length);
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_gets_the_same_answer_as_for_a_board_that_does_not_exist()
    {
        await using var seeded = await Seeded.Start(postgres);
        var carol = await seeded.App.SignedIn("carol");
        var before = System.Text.Json.JsonSerializer.Serialize(await seeded.Board());
        var routes = seeded.App.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.Contains("{boardId"))
            .SelectMany(e => e.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods.Select(m => (m, e.RoutePattern.RawText!)))
            .ToList();
        var missing = await carol.Get($"/api/boards/{Guid.NewGuid()}").Refused(HttpStatusCode.NotFound);

        foreach (var (method, pattern) in routes)
        {
            var url = System.Text.RegularExpressions.Regex.Replace(
                pattern.Replace("{boardId:guid}", seeded.BoardId.ToString()), "\\{[^}]+\\}", Guid.NewGuid().ToString());
            // A body that is valid for every change, so that only membership can be the reason.
            var body = new
            {
                name = "x", title = "x", email = "carol@example.test", offset = 1, color = 0, version = 0, placeVersion = 0,
                listId = Guid.NewGuid(), description = "", labelIds = Array.Empty<Guid>(), assigneeIds = Array.Empty<Guid>(),
                checklist = Array.Empty<object>(),
            };
            var answer = await carol.Send(new HttpMethod(method), url, method == "GET" ? null : body);

            Assert.True(answer.StatusCode == HttpStatusCode.NotFound, $"{method} {pattern}: {(int)answer.StatusCode}");
            Assert.Equal(missing, await Task.FromResult(answer).Refused(HttpStatusCode.NotFound));
        }

        Assert.NotEmpty(routes);
        Assert.Equal(before, System.Text.Json.JsonSerializer.Serialize(await seeded.Board()));
    }

    [Fact]
    public async Task Only_the_owner_deletes_a_board_and_then_it_is_gone_for_everyone_but_not_erased()
    {
        await using var seeded = await Seeded.Start(postgres);
        var bob = await seeded.App.SignedIn("bob");

        await bob.Delete(seeded.Url).Refused(HttpStatusCode.Forbidden);
        Assert.Equal(HttpStatusCode.NoContent, (await seeded.Alice.Delete(seeded.Url)).StatusCode);

        await seeded.Alice.Get(seeded.Url).Refused(HttpStatusCode.NotFound);
        await bob.Get(seeded.Url).Refused(HttpStatusCode.NotFound);
        Assert.Empty(await bob.Get("/api/boards").Read<List<BoardSummaryDto>>());

        // Only the database can show that nothing was erased.
        await using var scope = seeded.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Boards.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(4, await db.Lists.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(8, await db.Cards.CountAsync(TestContext.Current.CancellationToken));
    }
}

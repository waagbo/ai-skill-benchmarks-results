using System.Net;
using System.Net.Http.Json;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

public sealed class SeedTests(PostgresServer postgres)
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_restart_keeps_the_data_and_does_not_seed_again()
    {
        await using var first = new SeededTaskBoardApp(postgres);
        var alice = await (await first.SignInAsync("alice@example.test"))
            .GetFromJsonAsync<UserDto>("/api/session", cancel);

        await using var restarted = new SeededTaskBoardApp(postgres) { ConnectionString = first.ConnectionString };

        var aliceAgain = await (await restarted.SignInAsync("alice@example.test"))
            .GetFromJsonAsync<UserDto>("/api/session", cancel);
        Assert.Equal(alice, aliceAgain);
    }

    [Fact]
    public async Task A_database_that_has_a_User_is_not_seeded()
    {
        await using var app = new TaskBoardApp(postgres);
        await app.CreateUserAsync();

        await using var development = new SeededTaskBoardApp(postgres) { ConnectionString = app.ConnectionString };

        Assert.Equal(HttpStatusCode.Unauthorized, await SignInAsAlice(development));
    }

    [Fact]
    public async Task Nothing_is_seeded_outside_Development()
    {
        await using var app = new TaskBoardApp(postgres);
        Assert.Equal(HttpStatusCode.Unauthorized, await SignInAsAlice(app));

        await app.CreateUserAsync();
        await using var restarted = new TaskBoardApp(postgres) { ConnectionString = app.ConnectionString };

        Assert.Equal(HttpStatusCode.Unauthorized, await SignInAs(restarted, "dave@example.test"));
    }

    [Fact]
    public async Task The_seed_has_Website_relaunch_owned_by_Alice_with_Bob_as_Editor_and_nothing_for_Carol()
    {
        await using var app = new SeededTaskBoardApp(postgres);
        var alice = await app.SignInAsync("alice@example.test");
        var bob = await app.SignInAsync("bob@example.test");
        var carol = await app.SignInAsync("carol@example.test");

        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        var board = (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(
            [("Alice Berg", BoardRole.Owner), ("Bob Lind", BoardRole.Editor), ("Dave Holm", BoardRole.Viewer)],
            board.Members.Select(m => (m.Name, m.Role)));
        Assert.Equal([tile], (await bob.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        Assert.Empty((await carol.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
    }

    [Fact]
    public async Task The_seeded_Board_has_its_four_Lists_in_order()
    {
        await using var app = new SeededTaskBoardApp(postgres);
        var alice = await app.SignInAsync("alice@example.test");
        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);

        var lists = await alice.GetListsAsync(tile.Id);

        Assert.Equal(["Backlog", "In progress", "Review", "Done"], lists.Select(list => list.Name));
    }

    [Fact]
    public async Task The_seeded_Cards_are_in_their_Lists_and_the_pricing_page_has_its_description()
    {
        await using var app = new SeededTaskBoardApp(postgres);
        var alice = await app.SignInAsync("alice@example.test");
        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);

        var board = (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;

        Assert.Equal(
            [
                "Backlog: Write the redirect map, Choose an analytics tool, Collect customer quotes",
                "In progress: Design the pricing page, Move the blog to the new CMS",
                "Review: Accessibility audit, Contact form with spam filter",
                "Done: Set up the staging environment",
            ],
            board.Lists.Select(list =>
                $"{list.Name}: {string.Join(", ", board.Cards.Where(c => c.ListId == list.Id).Select(c => c.Title))}"));
        Assert.Equal(
            "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
            board.Cards.Single(c => c.Title == "Design the pricing page").Description);
    }

    [Fact]
    public async Task The_seeded_Cards_have_the_Labels_of_the_seed_data()
    {
        await using var app = new SeededTaskBoardApp(postgres);
        var alice = await app.SignInAsync("alice@example.test");
        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);

        var board = (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;

        Assert.Equal(
            [
                "Accessibility audit: Design, Research",
                "Choose an analytics tool: Research",
                "Collect customer quotes: Content, Marketing",
                "Contact form with spam filter: Development",
                "Design the pricing page: Design",
                "Move the blog to the new CMS: Development, Content",
                "Set up the staging environment: Development",
                "Write the redirect map: Content",
            ],
            board.Cards.OrderBy(c => c.Title, StringComparer.Ordinal).Select(card =>
                $"{card.Title}: {string.Join(", ", card.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name))}"));
    }

    [Fact]
    public async Task The_seeded_Cards_have_the_Assignees_of_the_seed_data()
    {
        await using var app = new SeededTaskBoardApp(postgres);
        var alice = await app.SignInAsync("alice@example.test");
        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);

        var board = (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;

        Assert.Equal(
            [
                "Accessibility audit: Bob Lind",
                "Choose an analytics tool: Bob Lind",
                "Collect customer quotes: ",
                "Contact form with spam filter: Alice Berg",
                "Design the pricing page: Alice Berg",
                "Move the blog to the new CMS: Alice Berg, Bob Lind",
                "Set up the staging environment: Bob Lind",
                "Write the redirect map: ",
            ],
            board.Cards.OrderBy(c => c.Title, StringComparer.Ordinal).Select(card =>
                $"{card.Title}: {string.Join(", ", board.Members.Where(m => card.AssigneeIds.Contains(m.UserId)).Select(m => m.Name))}"));
    }

    [Fact]
    public async Task The_seeded_Due_dates_are_relative_to_the_day_of_seeding()
    {
        var before = DateOnly.FromDateTime(DateTime.Today);
        await using var app = new SeededTaskBoardApp(postgres);
        var alice = await app.SignInAsync("alice@example.test");
        var after = DateOnly.FromDateTime(DateTime.Today);
        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);

        var board = (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;

        // The two days differ only when the test runs over midnight.
        var seeded = board.Cards.Single(c => c.Title == "Choose an analytics tool").DueDate!.Value.AddDays(-14);
        Assert.InRange(seeded, before, after);
        Assert.Equal(
            new Dictionary<string, DateOnly?>
            {
                ["Write the redirect map"] = null,
                ["Choose an analytics tool"] = seeded.AddDays(14),
                ["Collect customer quotes"] = null,
                ["Design the pricing page"] = seeded.AddDays(2),
                ["Move the blog to the new CMS"] = seeded.AddDays(-1),
                ["Accessibility audit"] = seeded.AddDays(1),
                ["Contact form with spam filter"] = null,
                ["Set up the staging environment"] = null,
            },
            board.Cards.ToDictionary(c => c.Title, c => c.DueDate));
    }

    [Fact]
    public async Task An_empty_database_is_seeded_with_Dave_as_Viewer_of_Website_relaunch()
    {
        await using var app = new SeededTaskBoardApp(postgres);

        var dave = await app.SignInAsync("dave@example.test");

        var tile = Assert.Single((await dave.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        var board = (await dave.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;
        Assert.Equal(("Website relaunch", BoardRole.Viewer), (board.Name, board.Role));
        Assert.Equal("Dave Holm", (await dave.GetFromJsonAsync<UserDto>("/api/session", cancel))!.Name);
    }

    [Fact]
    public async Task A_database_with_data_gets_Dave_as_Viewer_of_every_Website_relaunch_that_Alice_owns()
    {
        await using var before = new TaskBoardApp(postgres);
        var aliceUser = await before.CreateUserAsync("Alice Berg", "alice@example.test");
        var alice = await before.SignInAsync(aliceUser.Email);
        var (_, other) = await before.SignInNewUserAsync();
        var first = await alice.CreateBoardAsync("Website relaunch");
        var second = await alice.CreateBoardAsync("Website relaunch");
        await alice.CreateBoardAsync("Something else");
        var deleted = await alice.CreateBoardAsync("Website relaunch");
        (await alice.DeleteAsync($"/api/boards/{deleted.Id}", cancel)).EnsureSuccessStatusCode();
        var notHers = await other.CreateBoardAsync("Website relaunch");
        await before.AddMemberAsync(notHers.Id, aliceUser);

        await using var app = new SeededTaskBoardApp(postgres) { ConnectionString = before.ConnectionString };

        var dave = await app.SignInAsync("dave@example.test");
        var tiles = (await dave.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!;
        Assert.Equal(new[] { first.Id, second.Id }.Order(), tiles.Select(tile => tile.Id).Order());
        foreach (var tile in tiles)
        {
            var board = (await dave.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;
            Assert.Equal(BoardRole.Viewer, board.Role);
        }
    }

    [Fact]
    public async Task With_no_Website_relaunch_of_Alices_Dave_is_created_on_no_Board()
    {
        await using var before = new TaskBoardApp(postgres);
        var (_, other) = await before.SignInNewUserAsync();
        await other.CreateBoardAsync("Website relaunch");

        await using var app = new SeededTaskBoardApp(postgres) { ConnectionString = before.ConnectionString };

        var dave = await app.SignInAsync("dave@example.test");
        Assert.Empty((await dave.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
    }

    [Fact]
    public async Task A_removed_Dave_stays_removed_after_a_restart()
    {
        await using var first = new SeededTaskBoardApp(postgres);
        var alice = await first.SignInAsync("alice@example.test");
        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        var board = (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;
        var daveId = board.Members.Single(m => m.Email == "dave@example.test").UserId;
        (await alice.DeleteAsync($"/api/boards/{tile.Id}/members/{daveId}", cancel)).EnsureSuccessStatusCode();
        await alice.CreateBoardAsync("Website relaunch");

        await using var restarted = new SeededTaskBoardApp(postgres) { ConnectionString = first.ConnectionString };

        var dave = await restarted.SignInAsync("dave@example.test");
        Assert.Empty((await dave.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
    }

    private Task<HttpStatusCode> SignInAsAlice(TaskBoardApp app) => SignInAs(app, "alice@example.test");

    private async Task<HttpStatusCode> SignInAs(TaskBoardApp app, string email) =>
        (await app.CreateBrowser()
            .PostAsJsonAsync("/api/session", new SignInRequest(email, TaskBoardApp.Password), cancel))
        .StatusCode;
}

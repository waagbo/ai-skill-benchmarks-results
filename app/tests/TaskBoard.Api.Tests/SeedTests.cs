using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Server.Data;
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
    public async Task A_database_that_has_a_User_gets_no_seed_data_but_Dave()
    {
        await using var app = new TaskBoardApp(postgres);
        await app.CreateUserAsync();

        await using var development = new SeededTaskBoardApp(postgres) { ConnectionString = app.ConnectionString };

        Assert.Equal(HttpStatusCode.Unauthorized, await SignInStatusAsync(development, "alice@example.test"));
        var dave = await development.SignInAsync("dave@example.test");
        Assert.Empty((await dave.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
    }

    [Fact]
    public async Task A_database_with_data_gets_Dave_as_Viewer_of_each_Website_relaunch_that_Alice_owns()
    {
        await using var app = new TaskBoardApp(postgres);
        var (alice, alices) = await SignInAsNewAliceAsync(app);
        var (_, others) = await app.SignInNewUserAsync();
        var first = await alices.CreateBoardAsync("Website relaunch");
        var second = await alices.CreateBoardAsync("Website relaunch");
        var deleted = await alices.CreateBoardAsync("Website relaunch");
        (await alices.DeleteAsync($"/api/boards/{deleted.Id}", cancel)).EnsureSuccessStatusCode();
        await alices.CreateBoardAsync("Website redesign");
        var notHers = await others.CreateBoardAsync("Website relaunch");
        await app.AddMemberAsync(notHers.Id, alice);

        await using var development = new SeededTaskBoardApp(postgres) { ConnectionString = app.ConnectionString };
        var dave = await (await development.SignInAsync("dave@example.test"))
            .GetFromJsonAsync<UserDto>("/api/session", cancel);

        Assert.Equal("Dave Holm", dave!.Name);
        // The database and not Dave's overview, which would leave out a Deleted board either way.
        await using var scope = development.Services.CreateAsyncScope();
        var memberships = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Memberships
            .Where(m => m.UserId == dave.Id)
            .ToListAsync(cancel);
        Assert.Equal(
            new[] { (first.Id, BoardRole.Viewer), (second.Id, BoardRole.Viewer) }.Order(),
            memberships.Select(m => (m.BoardId, m.Role)).Order());
    }

    [Fact]
    public async Task Once_Dave_exists_a_restart_leaves_him_as_the_Owner_has_made_him()
    {
        await using var first = new SeededTaskBoardApp(postgres);
        var alice = await first.SignInAsync("alice@example.test");
        var board = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        var dave = (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{board.Id}", cancel))!
            .Members.Single(m => m.Email == "dave@example.test");
        var member = $"/api/boards/{board.Id}/members/{dave.UserId}";
        (await alice.PutAsJsonAsync(member, new ChangeRoleRequest(BoardRole.Editor), cancel)).EnsureSuccessStatusCode();

        await using var second = new SeededTaskBoardApp(postgres) { ConnectionString = first.ConnectionString };
        alice = await second.SignInAsync("alice@example.test");

        Assert.Equal(BoardRole.Editor, (await DaveOnTheBoardAsync())!.Role);

        (await alice.DeleteAsync(member, cancel)).EnsureSuccessStatusCode();
        await alice.CreateBoardAsync("Website relaunch");

        await using var third = new SeededTaskBoardApp(postgres) { ConnectionString = first.ConnectionString };
        alice = await third.SignInAsync("alice@example.test");

        Assert.Null(await DaveOnTheBoardAsync());
        var daves = await third.SignInAsync("dave@example.test");
        Assert.Empty((await daves.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);

        async Task<MemberDto?> DaveOnTheBoardAsync() =>
            (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{board.Id}", cancel))!
                .Members.SingleOrDefault(m => m.UserId == dave.UserId);
    }

    [Fact]
    public async Task Nothing_is_seeded_outside_Development()
    {
        await using var app = new TaskBoardApp(postgres);
        var (_, alice) = await SignInAsNewAliceAsync(app);
        await alice.CreateBoardAsync("Website relaunch");

        await using var restarted = new TaskBoardApp(postgres) { ConnectionString = app.ConnectionString };

        Assert.Equal(HttpStatusCode.Unauthorized, await SignInStatusAsync(restarted, "dave@example.test"));
        Assert.Equal(HttpStatusCode.Unauthorized, await SignInStatusAsync(restarted, "bob@example.test"));
    }

    [Fact]
    public async Task The_seed_has_Website_relaunch_of_Alice_with_Bob_as_Editor_Dave_as_Viewer_and_nothing_for_Carol()
    {
        await using var app = new SeededTaskBoardApp(postgres);
        var alice = await app.SignInAsync("alice@example.test");
        var bob = await app.SignInAsync("bob@example.test");
        var carol = await app.SignInAsync("carol@example.test");
        var dave = await app.SignInAsync("dave@example.test");

        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        var board = (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(
            [("Alice Berg", BoardRole.Owner), ("Bob Lind", BoardRole.Editor), ("Dave Holm", BoardRole.Viewer)],
            board.Members.Select(m => (m.Name, m.Role)));
        Assert.Equal([tile], (await bob.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        Assert.Equal([tile], (await dave.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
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
    public async Task The_seeded_pricing_page_has_the_two_Comments_with_Bobs_first()
    {
        await using var app = new SeededTaskBoardApp(postgres);
        var alice = await app.SignInAsync("alice@example.test");
        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        var board = (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;
        var pricing = board.Cards.Single(c => c.Title == "Design the pricing page");

        var comments = await alice.GetCommentsAsync(tile.Id, pricing.Id);

        Assert.Equal(
            [
                ("Bob Lind", "The yearly price is missing in the third plan."),
                ("Alice Berg", "Added. Can you check the wording?"),
            ],
            comments.Select(c => (c.AuthorName, c.Text)));
        Assert.True(comments[0].WrittenAt < comments[1].WrittenAt);
        Assert.Equal(2, board.Cards.Sum(c => c.CommentCount));
    }

    [Fact]
    public async Task A_database_with_data_gets_no_seed_Comments()
    {
        await using var app = new TaskBoardApp(postgres);
        var (_, alice) = await SignInAsNewAliceAsync(app);
        var tile = await alice.CreateBoardAsync("Website relaunch");
        var list = await alice.AddListAsync(tile.Id, "In progress");
        var pricing = await alice.AddCardAsync(tile.Id, list.Id, "Design the pricing page");

        await using var development = new SeededTaskBoardApp(postgres) { ConnectionString = app.ConnectionString };
        var again = await development.SignInAsync("alice@example.test");

        Assert.Empty(await again.GetCommentsAsync(tile.Id, pricing.Id));
    }

    /// <summary>A User with Alice's email, as a database that was seeded before has.</summary>
    private static async Task<(UserDto User, HttpClient Browser)> SignInAsNewAliceAsync(TaskBoardApp app)
    {
        var alice = await app.CreateUserAsync("Alice Berg", "alice@example.test");
        return (alice, await app.SignInAsync(alice.Email));
    }

    private async Task<HttpStatusCode> SignInStatusAsync(TaskBoardApp app, string email) =>
        (await app.CreateBrowser()
            .PostAsJsonAsync("/api/session", new SignInRequest(email, TaskBoardApp.Password), cancel))
        .StatusCode;
}

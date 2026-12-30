using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Tests;

/// <summary>Seed data, lists, cards and what is kept.</summary>
public sealed class BoardTests(PostgresServer postgres)
{
    [Fact]
    public async Task An_empty_database_is_seeded_as_described_in_the_task()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var board = await (await app.SignInAsync("alice")).GetSeededBoardAsync();
        var today = DateOnly.FromDateTime(DateTime.Now);
        var labels = board.Labels.ToDictionary(l => l.Id, l => l.Name);
        var people = board.Members.ToDictionary(m => m.User.Id, m => m.User.DisplayName.Split(' ')[0]);

        var rows = board.Lists.SelectMany(list => list.Cards.Select(card => string.Join(" | ",
            list.Name,
            card.Title,
            string.Join(", ", card.LabelIds.Select(id => labels[id])),
            card.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString("+0;-0") : "",
            card.Checklist.Count > 0 ? $"{card.Checklist.Count(i => i.IsDone)} of {card.Checklist.Count}" : "",
            string.Join(", ", card.AssigneeIds.Select(id => people[id])))));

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
        Assert.Equal(["Alice Berg", "Bob Lind"], board.Members.Select(m => m.User.DisplayName));
        Assert.True(board.Members[0].IsOwner);
    }

    [Fact]
    public async Task Changes_are_still_there_after_a_restart_and_nothing_is_seeded_twice()
    {
        var database = postgres.NewDatabase();
        Guid boardId;
        await using (var first = new TestApp(database))
        {
            var alice = await first.SignInAsync("alice");
            var board = await alice.GetSeededBoardAsync();
            boardId = board.Id;
            await alice.SendForBoardAsync(HttpMethod.Post, $"/api/boards/{boardId}/lists", new CreateListRequest("Later"));
        }

        await using var second = new TestApp(database);
        var reloaded = await (await second.SignInAsync("alice")).GetSeededBoardAsync();

        Assert.Equal(boardId, reloaded.Id);
        Assert.Equal(["Backlog", "In progress", "Review", "Done", "Later"], reloaded.Lists.Select(l => l.Name));
        Assert.Equal(8, reloaded.Lists.Sum(l => l.Cards.Count));
    }

    [Fact]
    public async Task Cards_move_within_and_between_lists()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");
        var board = await alice.GetSeededBoardAsync();
        var redirect = board.Card("Write the redirect map").Id;
        var move = $"/api/boards/{board.Id}/cards/{redirect}/move";
        var backlog = board.List("Backlog").Id;
        var review = board.List("Review").Id;

        // To the end of its own list.
        board = await alice.SendForBoardAsync(HttpMethod.Post, move, new MoveCardRequest(backlog, null));
        Assert.Equal(["Choose an analytics tool", "Collect customer quotes", "Write the redirect map"], board.Titles("Backlog"));

        // Between two cards of another list.
        board = await alice.SendForBoardAsync(
            HttpMethod.Post, move, new MoveCardRequest(review, board.Card("Contact form with spam filter").Id));
        Assert.Equal(["Choose an analytics tool", "Collect customer quotes"], board.Titles("Backlog"));
        Assert.Equal(["Accessibility audit", "Write the redirect map", "Contact form with spam filter"], board.Titles("Review"));

        // In front of itself changes nothing.
        board = await alice.SendForBoardAsync(HttpMethod.Post, move, new MoveCardRequest(review, redirect));
        Assert.Equal(["Accessibility audit", "Write the redirect map", "Contact form with spam filter"], board.Titles("Review"));

        await AssertPositionsAreContiguousAsync(app);
    }

    [Fact]
    public async Task Lists_can_be_added_renamed_and_reordered()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");
        var board = await alice.GetSeededBoardAsync();
        var lists = $"/api/boards/{board.Id}/lists";
        var done = board.List("Done").Id;

        await alice.SendForBoardAsync(HttpMethod.Put, $"{lists}/{done}", new RenameListRequest("  Shipped  "));
        await alice.SendForBoardAsync(HttpMethod.Post, $"{lists}/{done}/move", new MoveListRequest(int.MinValue));
        await alice.SendForBoardAsync(HttpMethod.Post, $"{lists}/{done}/move", new MoveListRequest(int.MaxValue));
        await alice.SendForBoardAsync(HttpMethod.Post, $"{lists}/{done}/move", new MoveListRequest(-1));
        board = await alice.SendForBoardAsync(HttpMethod.Post, $"{lists}/{done}/move", new MoveListRequest(-1));

        Assert.Equal(["Backlog", "Shipped", "In progress", "Review"], board.Lists.Select(l => l.Name));
        await alice.AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Post, lists, new CreateListRequest("   "));
        await alice.AssertStatusAsync(
            HttpStatusCode.BadRequest, HttpMethod.Post, lists, new CreateListRequest(new string('x', Limits.ListName + 1)));
    }

    [Fact]
    public async Task Simultaneous_changes_do_not_corrupt_the_order()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");
        var board = await alice.GetSeededBoardAsync();
        var backlog = board.List("Backlog").Id;
        var done = board.List("Done").Id;

        await Task.WhenAll(Enumerable.Range(0, 10).Select(i => alice.SendForBoardAsync(
            HttpMethod.Post, $"/api/boards/{board.Id}/lists/{backlog}/cards", new CreateCardRequest($"Card {i}"))));
        board = await alice.GetBoardAsync(board.Id);
        await Task.WhenAll(board.List("Backlog").Cards.Take(8).Select(card => alice.SendForBoardAsync(
            HttpMethod.Post, $"/api/boards/{board.Id}/cards/{card.Id}/move", new MoveCardRequest(done, null))));

        board = await alice.GetBoardAsync(board.Id);
        Assert.Equal(5, board.List("Backlog").Cards.Count);
        Assert.Equal(9, board.List("Done").Cards.Count);
        await AssertPositionsAreContiguousAsync(app);
    }

    [Fact]
    public async Task Saving_a_card_stores_every_field()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");
        var board = await alice.GetSeededBoardAsync();
        var card = board.Card("Design the pricing page");
        var bobId = board.Members.Single(m => !m.IsOwner).User.Id;
        var research = board.Labels.Single(l => l.Name == "Research").Id;
        var content = board.Labels.Single(l => l.Name == "Content").Id;
        var kept = card.Checklist[3];

        board = await alice.SendForBoardAsync(
            HttpMethod.Put,
            $"/api/boards/{board.Id}/cards/{card.Id}",
            new UpdateCardRequest(
                card.Version,
                "  Pricing page  ",
                "First\r\nSecond",
                new DateOnly(2030, 1, 31),
                board.List("Done").Id,
                [research, content],
                [bobId],
                [new ChecklistItemDto(Guid.NewGuid(), "New item", false), kept with { IsDone = true }]));

        var saved = board.Card("Pricing page");
        Assert.Equal("First\nSecond", saved.Description);
        Assert.Equal(new DateOnly(2030, 1, 31), saved.DueDate);
        Assert.Equal([research, content], saved.LabelIds);
        Assert.Equal([bobId], saved.AssigneeIds);
        Assert.Equal(["New item", "Draw the tablet version"], saved.Checklist.Select(i => i.Text));
        Assert.Equal(kept.Id, saved.Checklist[1].Id);
        Assert.True(saved.Checklist[1].IsDone);
        Assert.Equal(["Set up the staging environment", "Pricing page"], board.Titles("Done"));
        await AssertPositionsAreContiguousAsync(app);
    }

    [Fact]
    public async Task An_edit_based_on_an_old_version_is_rejected_but_moving_a_card_is_not_an_edit()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");
        var bob = await app.SignInAsync("bob");
        var board = await alice.GetSeededBoardAsync();
        var opened = board.Card("Write the redirect map");
        var uri = $"/api/boards/{board.Id}/cards/{opened.Id}";

        await bob.SendForBoardAsync(HttpMethod.Post, $"{uri}/move", new MoveCardRequest(board.List("Done").Id, null));
        await alice.SendForBoardAsync(HttpMethod.Put, uri, opened.Unchanged() with { Title = "Alice's title" });

        await bob.AssertStatusAsync(HttpStatusCode.Conflict, HttpMethod.Put, uri, opened.Unchanged() with { Title = "Bob's title" });
        Assert.Contains("Alice's title", (await alice.GetBoardAsync(board.Id)).Titles("Done"));
    }

    [Fact]
    public async Task Invalid_card_edits_are_rejected_and_change_nothing()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");
        var board = await alice.GetSeededBoardAsync();
        var card = board.Card("Design the pricing page");
        var uri = $"/api/boards/{board.Id}/cards/{card.Id}";

        UpdateCardRequest[] invalid =
        [
            card.Unchanged() with { Title = " " },
            card.Unchanged() with { Title = new string('x', Limits.CardTitle + 1) },
            card.Unchanged() with { Description = new string('x', Limits.CardDescription + 1) },
            card.Unchanged() with { AssigneeIds = [Guid.NewGuid()] },
            card.Unchanged() with { LabelIds = [Guid.NewGuid()] },
            card.Unchanged() with { Checklist = [new ChecklistItemDto(Guid.Empty, "", false)] },
            card.Unchanged() with { MoveToListId = Guid.NewGuid() },
        ];
        foreach (var request in invalid)
        {
            await alice.AssertStatusAsync(HttpStatusCode.BadRequest, HttpMethod.Put, uri, request);
        }

        Assert.Equivalent(board, await alice.GetBoardAsync(board.Id), strict: true);
    }

    [Fact]
    public async Task Removing_a_card_closes_the_gap()
    {
        await using var app = new TestApp(postgres.NewDatabase());
        var alice = await app.SignInAsync("alice");
        var board = await alice.GetSeededBoardAsync();

        board = await alice.SendForBoardAsync(
            HttpMethod.Delete, $"/api/boards/{board.Id}/cards/{board.Card("Choose an analytics tool").Id}");

        Assert.Equal(["Write the redirect map", "Collect customer quotes"], board.Titles("Backlog"));
        await AssertPositionsAreContiguousAsync(app);
    }

    private static async Task AssertPositionsAreContiguousAsync(TestApp app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cards = await db.Cards.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);

        foreach (var list in cards.GroupBy(c => c.ListId))
        {
            Assert.Equal(Enumerable.Range(0, list.Count()), list.Select(c => c.Position).Order());
        }
    }
}

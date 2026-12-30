using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class CardTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_card_goes_last_in_its_list()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo");

        var first = await app.AddCardAsync(client, lists[0], "  First  ");
        await app.AddCardAsync(client, lists[0], "Second");

        Assert.Equal("First", first.Title);
        Assert.Equal(["First", "Second"], (await BoardAsync(client, board)).Lists[0].Cards.Select(c => c.Title));
    }

    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(200, HttpStatusCode.Created)]
    [InlineData(201, HttpStatusCode.BadRequest)]
    public async Task A_card_title_has_1_to_200_characters(int length, HttpStatusCode expected)
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (_, lists) = await app.CreateBoardWithListsAsync(client, "Todo");

        var response = await client.PostAsJsonAsync(
            $"/api/lists/{lists[0]}/cards", new AddCardRequest(new string('a', length)), Ct);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Saving_changes_the_fields_and_moving_puts_the_card_last_in_the_new_list()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo", "Done");
        var card = await app.AddCardAsync(client, lists[0], "Move me");
        await app.AddCardAsync(client, lists[0], "Stays");
        await app.AddCardAsync(client, lists[1], "Already there");

        var response = await SaveAsync(client, card with
        {
            Title = "Moved",
            Description = "Line one\nLine two",
            DueDate = new DateOnly(2027, 3, 4),
            ListId = lists[1],
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await BoardAsync(client, board);
        Assert.Equal(["Stays"], after.Lists[0].Cards.Select(c => c.Title));
        Assert.Equal(["Already there", "Moved"], after.Lists[1].Cards.Select(c => c.Title));
        var moved = after.Lists[1].Cards[1];
        Assert.Equal("Line one\nLine two", moved.Description);
        Assert.Equal(new DateOnly(2027, 3, 4), moved.DueDate);
        Assert.Equal(card.Version + 1, moved.Version);
    }

    [Fact]
    public async Task A_save_from_an_old_version_changes_nothing()
    {
        using var alice = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(alice, "Todo", "Done");
        var opened = await app.AddCardAsync(alice, lists[0], "Original");
        await SaveAsync(alice, opened with { Title = "Changed by the other person" });

        var response = await SaveAsync(alice, opened with { Title = "Mine", ListId = lists[1] });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var after = await BoardAsync(alice, board);
        Assert.Equal("Changed by the other person", Assert.Single(after.Lists[0].Cards).Title);
        Assert.Empty(after.Lists[1].Cards);
    }

    [Fact]
    public async Task A_save_of_a_card_archived_in_the_meantime_changes_nothing()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (_, lists) = await app.CreateBoardWithListsAsync(client, "Todo");
        var opened = await app.AddCardAsync(client, lists[0], "Original");
        await using var db = await app.CreateDbContextAsync();
        await db.Cards.Where(c => c.Id == opened.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ArchivedAt, DateTimeOffset.UtcNow), Ct);

        var response = await SaveAsync(client, opened with { Title = "Mine" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Original", (await db.Cards.AsNoTracking().SingleAsync(c => c.Id == opened.Id, Ct)).Title);
    }

    [Fact]
    public async Task Saving_without_a_change_does_not_make_other_copies_stale()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo");
        var card = await app.AddCardAsync(client, lists[0], "Same");

        await SaveAsync(client, card);

        Assert.Equal(card.Version, (await BoardAsync(client, board)).Lists[0].Cards[0].Version);
    }

    [Fact]
    public async Task A_save_is_validated()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (_, lists) = await app.CreateBoardWithListsAsync(client, "Todo");
        var (_, otherLists) = await app.CreateBoardWithListsAsync(client, "Elsewhere");
        var card = await app.AddCardAsync(client, lists[0], "Card");

        HttpResponseMessage[] responses =
        [
            await SaveAsync(client, card with { Title = " " }),
            await SaveAsync(client, card with { Title = new string('a', 201) }),
            await SaveAsync(client, card with { Description = new string('a', 10_001) }),
            await SaveAsync(client, card with { ListId = otherLists[0] }),
            await SaveAsync(client, card with { ListId = Guid.NewGuid() }),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
        var longest = await SaveAsync(client, card with { Description = new string('a', 10_000) });
        Assert.Equal(HttpStatusCode.NoContent, longest.StatusCode);
    }

    [Fact]
    public async Task Someone_who_is_not_on_the_board_cannot_add_or_save_cards()
    {
        using var bob = await app.SignInAsync("bob@example.test");
        using var carol = await app.SignInAsync("carol@example.test");
        var (_, lists) = await app.CreateBoardWithListsAsync(bob, "Todo");
        var card = await app.AddCardAsync(bob, lists[0], "Private");

        var add = await carol.PostAsJsonAsync($"/api/lists/{lists[0]}/cards", new AddCardRequest("x"), Ct);
        var save = await SaveAsync(carol, card with { Title = "x" });

        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, save.StatusCode);
    }

    [Fact]
    public async Task A_card_added_while_its_list_is_removed_is_never_left_behind()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(
            client, [.. Enumerable.Range(0, 10).Select(i => $"List {i}")]);

        await Task.WhenAll(lists.SelectMany(list => new Task[]
        {
            client.PostAsJsonAsync($"/api/lists/{list}/cards", new AddCardRequest("Racer"), Ct),
            client.DeleteAsync($"/api/lists/{list}", Ct),
        }));

        await using var db = await app.CreateDbContextAsync();
        Assert.Empty(await db.Cards
            .Where(c => c.List.BoardId == board && c.List.RemovedAt != null && c.ArchivedAt == null)
            .ToListAsync(Ct));
    }

    [Fact]
    public async Task The_checklist_is_saved_with_the_card()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo");
        var card = await app.AddCardAsync(client, lists[0], "With list");

        await SaveAsync(client, card, [new(null, "one", false), new(null, "two", false), new(null, "three", false)]);
        var first = (await BoardAsync(client, board)).Lists[0].Cards[0];
        var response = await SaveAsync(client, first,
        [
            new(first.Checklist[0].Id, "one", true),
            new(first.Checklist[2].Id, "third", false),
        ]);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = (await BoardAsync(client, board)).Lists[0].Cards[0];
        Assert.Equal([("one", true), ("third", false)], after.Checklist.Select(i => (i.Text, i.Done)));
        Assert.Equal(card.Version + 2, after.Version);

        var invalid = await SaveAsync(client, after with { Title = "Not saved" }, [new(null, " ", false)]);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("With list", (await BoardAsync(client, board)).Lists[0].Cards[0].Title);
    }

    private static Task<HttpResponseMessage> SaveAsync(
        HttpClient client, CardDto card, List<ChecklistItemInput> checklist) =>
        client.PutAsJsonAsync(
            $"/api/cards/{card.Id}", UpdateCardRequest.From(card) with { Checklist = checklist }, Ct);

    private static Task<HttpResponseMessage> SaveAsync(HttpClient client, CardDto card) =>
        client.PutAsJsonAsync($"/api/cards/{card.Id}", UpdateCardRequest.From(card), Ct);

    private static async Task<BoardDetail> BoardAsync(HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{boardId}", Ct))!;
}

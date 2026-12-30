using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests;

/// <summary>Checklist items are saved with their Card, by the card dialog's Save.</summary>
public sealed class ChecklistTests(TaskBoardApp app, PostgresServer postgres) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Member_adds_items_which_the_Card_and_the_Board_then_show_in_the_order_added()
    {
        var (browser, board, card) = await NewCardAsync();

        var response = await browser.SaveCardAsync(board, card.Id, SaveCardRequest.From(card) with
        {
            Checklist = [new() { Text = "  Zebra ", Done = false }, new() { Text = "Apple", Done = true }],
        });

        Assert.Empty(card.Checklist);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await browser.GetCardAsync(board, card.Id);
        Assert.Equal([("Zebra", false), ("Apple", true)], Items(saved));
        Assert.True(saved.Version > card.Version);
        Assert.Equal(saved, Assert.Single(await browser.GetCardsAsync(board, card.ListId)));
    }

    [Fact]
    public async Task Items_are_ticked_unticked_and_renamed_and_each_keeps_its_place()
    {
        var (browser, board, card) = await NewCardAsync();
        card = await SaveWithItemsAsync(browser, board, card, ("One", false), ("Two", true), ("Three", false));
        var draft = SaveCardRequest.From(card);
        draft.Checklist[0].Done = true;
        draft.Checklist[1].Done = false;
        draft.Checklist[2].Text = " Renamed ";

        var response = await browser.SaveCardAsync(board, card.Id, draft);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await browser.GetCardAsync(board, card.Id);
        Assert.Equal([("One", true), ("Two", false), ("Renamed", false)], Items(saved));
        Assert.Equal(card.Checklist.Select(i => i.Id), saved.Checklist.Select(i => i.Id));
        Assert.True(saved.Version > card.Version);
    }

    [Fact]
    public async Task An_item_left_out_of_a_save_is_removed_and_new_ones_go_after_those_that_stay()
    {
        var (browser, board, card) = await NewCardAsync();
        card = await SaveWithItemsAsync(browser, board, card, ("One", false), ("Two", true), ("Three", false));
        var draft = SaveCardRequest.From(card);
        draft.Checklist.RemoveAt(1);
        draft.Checklist.Add(new() { Text = "Four", Done = false });

        var response = await browser.SaveCardAsync(board, card.Id, draft);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await browser.GetCardAsync(board, card.Id);
        Assert.Equal([("One", false), ("Three", false), ("Four", false)], Items(saved));
        Assert.True(saved.Version > card.Version);
        Assert.Equal(saved, Assert.Single(await browser.GetCardsAsync(board, card.ListId)));
    }

    /// <summary>The API cannot show this: it offers no way to see a removed item again (ADR-0001).</summary>
    [Fact]
    public async Task A_removed_item_is_still_stored()
    {
        var (browser, board, card) = await NewCardAsync();
        card = await SaveWithItemsAsync(browser, board, card, ("Given up", true));

        var response = await browser.SaveCardAsync(board, card.Id, SaveCardRequest.From(card) with { Checklist = [] });
        response.EnsureSuccessStatusCode();

        Assert.Empty((await browser.GetCardAsync(board, card.Id)).Checklist);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.ChecklistItems.SingleAsync(i => i.CardId == card.Id, cancel);
        Assert.Equal(("Given up", true), (stored.Text, stored.Done));
    }

    [Theory]
    [InlineData("""[null]""")]
    [InlineData("""null""")]
    [InlineData("""[{ "text": "", "done": false }]""")]
    [InlineData("""[{ "text": "   ", "done": false }]""")]
    [InlineData("""[{ "text": null, "done": false }]""")]
    [InlineData("""[{ "done": false }]""")]
    [InlineData("""[{ "text": "No tick" }]""")]
    [InlineData("""[{ "text": "201", "done": false }]""")]
    public async Task A_save_with_a_bad_item_is_refused_as_a_whole(string checklist)
    {
        var (browser, board, card) = await NewCardAsync();
        // Built from a good request, so that the Checklist is the only thing wrong with it.
        var request = JsonSerializer.SerializeToNode(
            SaveCardRequest.From(card) with { Title = "Changed" }, JsonSerializerOptions.Web)!.AsObject();
        request["checklist"] = JsonNode.Parse(checklist.Replace("201", new string('a', 201)));

        var response = await browser.PutAsJsonAsync($"/api/boards/{board}/cards/{card.Id}", request, cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(card, await browser.GetCardAsync(board, card.Id));
    }

    [Fact]
    public async Task A_save_naming_an_item_the_Card_does_not_have_is_refused_as_a_whole()
    {
        var (browser, board, card) = await NewCardAsync();
        var other = await browser.AddCardAsync(board, card.ListId, "Other");
        other = await SaveWithItemsAsync(browser, board, other, ("Theirs", false));
        card = await SaveWithItemsAsync(browser, board, card, ("Mine", false), ("Removed", false));
        var removed = SaveCardRequest.From(card).Checklist[1];
        var draft = SaveCardRequest.From(card);
        draft.Checklist.RemoveAt(1);
        (await browser.SaveCardAsync(board, card.Id, draft)).EnsureSuccessStatusCode();
        card = await browser.GetCardAsync(board, card.Id);
        var mine = SaveCardRequest.From(card).Checklist[0];

        foreach (var item in new[] { SaveCardRequest.From(other).Checklist[0], removed, mine })
        {
            // The last of these names the Card's own item a second time.
            var request = SaveCardRequest.From(card) with { Title = "Changed", Checklist = [mine, item] };

            var response = await browser.SaveCardAsync(board, card.Id, request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.Equal(card, await browser.GetCardAsync(board, card.Id));
        Assert.Equal(other, await browser.GetCardAsync(board, other.Id));
    }

    [Fact]
    public async Task A_save_that_leaves_the_Checklist_as_it_was_leaves_the_version()
    {
        var (browser, board, card) = await NewCardAsync();
        card = await SaveWithItemsAsync(browser, board, card, ("One", false), ("Two", true));

        var response = await browser.SaveCardAsync(board, card.Id, SaveCardRequest.From(card));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(card, await browser.GetCardAsync(board, card.Id));
    }

    [Fact]
    public async Task Of_saves_made_from_one_version_at_the_same_moment_only_one_changes_the_Checklist()
    {
        var (browser, board, card) = await NewCardAsync();

        var responses = await Task.WhenAll(Enumerable.Range(1, 6).Select(n => browser.SaveCardAsync(
            board, card.Id, SaveCardRequest.From(card) with
            {
                Checklist = [new() { Text = $"Save {n}", Done = false }],
            })));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Single((await browser.GetCardAsync(board, card.Id)).Checklist);
    }

    [Fact]
    public async Task Of_saves_ticking_one_item_at_the_same_moment_only_one_is_applied()
    {
        var (browser, board, first) = await NewCardAsync();

        for (var round = 0; round < 5; round++)
        {
            var card = await SaveWithItemsAsync(
                browser, board, await browser.AddCardAsync(board, first.ListId), ("Step", false));
            var draft = SaveCardRequest.From(card);
            draft.Checklist[0].Done = true;

            var responses = await Task.WhenAll(
                Enumerable.Range(1, 6).Select(_ => browser.SaveCardAsync(board, card.Id, draft)));

            var saved = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
            Assert.All(responses.Except([saved]), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        }
    }

    [Fact]
    public async Task The_seed_has_the_Checklists_of_the_task_with_the_pricing_pages_items_from_the_design()
    {
        await using var seeded = new SeededTaskBoardApp(postgres);
        var alice = await seeded.SignInAsync("alice@example.test");
        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);

        var cards = (await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!.Cards;

        Assert.Equal(
            [
                "Accessibility audit: 4 of 4",
                "Collect customer quotes: 0 of 4",
                "Design the pricing page: 3 of 5",
                "Move the blog to the new CMS: 6 of 9",
                "Set up the staging environment: 3 of 3",
            ],
            cards.Where(c => c.Checklist.Count > 0)
                .Select(c => $"{c.Title}: {c.Checklist.Count(i => i.Done)} of {c.Checklist.Count}")
                .Order(StringComparer.Ordinal));
        Assert.Equal(
            [
                ("Compare three layouts", true),
                ("Agree on the plan names", true),
                ("Draw the desktop version", true),
                ("Draw the tablet version", false),
                ("Review with sales", false),
            ],
            Items(cards.Single(c => c.Title == "Design the pricing page")));
    }

    /// <summary>Saves the Card with these as its new items, and returns it as it then is.</summary>
    private static async Task<CardDto> SaveWithItemsAsync(
        HttpClient browser, Guid boardId, CardDto card, params (string Text, bool Done)[] items)
    {
        var response = await browser.SaveCardAsync(boardId, card.Id, SaveCardRequest.From(card) with
        {
            Checklist = [.. items.Select(i => new ChecklistItemDraft { Text = i.Text, Done = i.Done })],
        });
        response.EnsureSuccessStatusCode();
        return await browser.GetCardAsync(boardId, card.Id);
    }

    private static IEnumerable<(string, bool)> Items(CardDto card) =>
        card.Checklist.Select(item => (item.Text, item.Done));

    /// <summary>A new Card on a new Board, owned by a new User.</summary>
    private async Task<(HttpClient Browser, Guid BoardId, CardDto Card)> NewCardAsync()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();
        var list = await browser.AddListAsync(board.Id, "To do");
        return (browser, board.Id, await browser.AddCardAsync(board.Id, list.Id));
    }
}

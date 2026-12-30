using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using TaskBoard.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class ChecklistTests(AppFactory app)
{
    [Fact]
    public async Task Website_relaunch_is_seeded_with_the_stated_Checklists()
    {
        var client = await app.SignedInClientAsync("bob@example.test");
        var seeded = Assert.Single(await client.ListBoardsAsync(), board => board.Name == "Website relaunch");
        var cards = (await client.GetBoardAsync(seeded.Id)).Cards;

        var progress = cards
            .Where(card => card.Checklist.Count > 0)
            .Select(card => (card.Title, card.Checklist.Count(item => item.Ticked), card.Checklist.Count))
            .Order();

        Assert.Equal(
            [
                ("Accessibility audit", 4, 4),
                ("Collect customer quotes", 0, 4),
                ("Design the pricing page", 3, 5),
                ("Move the blog to the new CMS", 6, 9),
                ("Set up the staging environment", 3, 3),
            ],
            progress);
        Assert.Equal(
            [
                ("Compare three layouts", true),
                ("Agree on the plan names", true),
                ("Draw the desktop version", true),
                ("Draw the tablet version", false),
                ("Review with sales", false),
            ],
            Contents(Assert.Single(cards, card => card.Title == "Design the pricing page")));
    }

    [Fact]
    public async Task Added_items_are_saved_in_order_with_their_text_trimmed()
    {
        var (client, board, card) = await NewCardAsync();

        await SaveAsync(client, board, card with { Checklist = [Item("  Book the room "), Item("Send invites", true)] });

        (string, bool)[] expected = [("Book the room", false), ("Send invites", true)];
        Assert.Equal(expected, Contents(await client.GetCardAsync(board, card.Id)));
        Assert.Equal(expected, Contents(Assert.Single((await client.GetBoardAsync(board)).Cards)));
    }

    [Fact]
    public async Task Items_can_be_ticked_unticked_and_renamed_and_stay_the_same_items()
    {
        var (client, board, card) = await NewCardAsync(Item("Draft"), Item("Publish", true));
        var ids = card.Checklist.Select(item => item.Id).ToArray();

        card.Checklist[0].Ticked = true;
        card.Checklist[1].Ticked = false;
        card.Checklist[1].Text = " Publish on Monday ";
        await SaveAsync(client, board, card);

        var read = await client.GetCardAsync(board, card.Id);
        Assert.Equal([("Draft", true), ("Publish on Monday", false)], Contents(read));
        Assert.Equal(ids, read.Checklist.Select(item => item.Id));
    }

    [Fact]
    public async Task An_item_left_out_of_a_save_is_really_removed()
    {
        var (client, board, card) = await NewCardAsync(Item("Keep"), Item("Mistake"), Item("Keep too"));
        var removed = card.Checklist[1];

        card.Checklist.Remove(removed);
        await SaveAsync(client, board, card);

        var read = await client.GetCardAsync(board, card.Id);
        Assert.Equal([("Keep", false), ("Keep too", false)], Contents(read));
        // Nothing is left of it to bring back.
        read.Checklist.Add(removed);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutCardAsync(board, read)).StatusCode);
    }

    [Theory]
    [InlineData("", "Enter a checklist item.")]
    [InlineData("   ", "Enter a checklist item.")]
    [InlineData(null, "Enter a checklist item.")]
    [InlineData(201, "A checklist item can be at most 200 characters.")]
    public async Task An_item_without_text_or_with_too_much_is_refused(object? textOrLength, string message)
    {
        var text = textOrLength is int length ? new string('a', length) : (string?)textOrLength;
        var (client, board, card) = await NewCardAsync(Item("Kept"));

        var added = await client.PutCardAsync(board, card with { Title = "Other", Checklist = [.. card.Checklist, Item(text!)] });
        var renamed = await client.PutCardAsync(board, card with { Checklist = [new() { Id = card.Checklist[0].Id, Text = text! }] });

        foreach (var response in new[] { added, renamed })
        {
            await AssertRefusedAsync(response, message);
        }

        await AssertUnchangedAsync(client, board, card);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[null]")]
    public async Task A_Checklist_that_is_not_a_list_of_items_is_refused(string json)
    {
        var (client, board, card) = await NewCardAsync(Item("Kept"));
        var body = JsonSerializer.SerializeToNode(card, JsonSerializerOptions.Web)!;
        body["checklist"] = JsonNode.Parse(json);

        var response = await client.PutAsJsonAsync(
            $"/api/boards/{board}/cards/{card.Id}", body, TestContext.Current.CancellationToken);

        await AssertRefusedAsync(response, "The Checklist can't be read.");
        await AssertUnchangedAsync(client, board, card);
    }

    [Fact]
    public async Task Another_Card_s_item_can_t_be_taken_over()
    {
        var (client, board, card) = await NewCardAsync(Item("Mine"));
        var (other, otherBoard, otherCard) = await NewCardAsync(Item("Theirs"));

        var response = await client.PutCardAsync(board, card with { Checklist = [new() { Id = otherCard.Checklist[0].Id, Text = "Taken" }] });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertUnchangedAsync(client, board, card);
        await AssertUnchangedAsync(other, otherBoard, otherCard);
    }

    private static async Task AssertRefusedAsync(HttpResponseMessage response, string message)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(message, problem.GetProperty("detail").GetString());
    }

    private static async Task AssertUnchangedAsync(HttpClient client, Guid board, CardData card)
    {
        var read = await client.GetCardAsync(board, card.Id);
        Assert.Equal((card.Title, card.Version), (read.Title, read.Version));
        Assert.Equal(
            card.Checklist.Select(item => (item.Id, item.Text, item.Ticked)),
            read.Checklist.Select(item => (item.Id, item.Text, item.Ticked)));
    }

    private static ChecklistItemData Item(string text, bool ticked = false) => new() { Text = text, Ticked = ticked };

    private static IEnumerable<(string, bool)> Contents(CardData card) =>
        card.Checklist.Select(item => (item.Text, item.Ticked));

    private static async Task SaveAsync(HttpClient client, Guid board, CardData card) =>
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutCardAsync(board, card)).StatusCode);

    /// <summary>A Card on a Board of its own, with these items, as the dialog opens it.</summary>
    private async Task<(HttpClient Client, Guid Board, CardData Card)> NewCardAsync(params ChecklistItemData[] items)
    {
        var client = await app.SignedInClientAsync("alice@example.test");
        var (board, lists) = await client.CreateBoardWithListsAsync("To do");
        var added = await client.AddCardAsync(board, lists[0].Id, "Card");
        var card = await client.GetCardAsync(board, added.Id);
        if (items.Length > 0)
        {
            await SaveAsync(client, board, card with { Checklist = [.. items] });
            card = await client.GetCardAsync(board, added.Id);
        }

        return (client, board, card);
    }
}

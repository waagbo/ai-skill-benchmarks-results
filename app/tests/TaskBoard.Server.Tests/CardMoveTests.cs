using System.Net;
using System.Net.Http.Json;
using TaskBoard.Data.Tests;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

/// <summary>Moving a card on the board, removing it and bringing it back.</summary>
public class CardMoveTests(PostgresFixture postgres) : ServerTest(postgres)
{
    private const string Map = "Write the redirect map";
    private const string Tool = "Choose an analytics tool";
    private const string Quotes = "Collect customer quotes";

    [Theory]
    [InlineData(Quotes, Map, new[] { Quotes, Map, Tool })]
    [InlineData(Map, Quotes, new[] { Tool, Map, Quotes })]
    [InlineData(Map, null, new[] { Tool, Quotes, Map })]
    [InlineData(Tool, Tool, new[] { Map, Tool, Quotes })]
    public async Task A_card_can_be_moved_within_its_list(string moved, string? before, string[] expected)
    {
        var card = await CardAsync(moved);

        await AssertStatusAsync(HttpStatusCode.NoContent, await MoveAsync(card.Id, card.ListId, card.ListId, before));

        Assert.Equal(expected, await TitlesAsync("Backlog"));
        // A new order is no change to the card, so an open dialog can still save it.
        Assert.Equal(card.Version, (await CardAsync(card.Id)).Version);
    }

    [Theory]
    [InlineData("Design the pricing page", new[] { Map, "Design the pricing page", "Move the blog to the new CMS" })]
    [InlineData("Move the blog to the new CMS", new[] { "Design the pricing page", Map, "Move the blog to the new CMS" })]
    [InlineData(null, new[] { "Design the pricing page", "Move the blog to the new CMS", Map })]
    public async Task A_card_can_be_moved_to_another_list(string? before, string[] expected)
    {
        var card = await CardAsync(Map);
        var target = await ListAsync("In progress");

        await AssertStatusAsync(HttpStatusCode.NoContent, await MoveAsync(card.Id, card.ListId, target.Id, before));

        Assert.Equal(expected, await TitlesAsync("In progress"));
        Assert.Equal([Tool, Quotes], await TitlesAsync("Backlog"));
    }

    [Fact]
    public async Task A_dialog_opened_before_a_move_to_another_list_cannot_move_the_card_back()
    {
        var opened = await CardAsync(Map);
        await MoveAsync(opened.Id, opened.ListId, (await ListAsync("Done")).Id, before: null);

        var response = await SaveAsync(Alice, opened.Id, Unchanged(opened));

        await AssertStatusAsync(HttpStatusCode.Conflict, response);
        Assert.Contains(Map, await TitlesAsync("Done"));
    }

    [Fact]
    public async Task A_move_from_a_list_that_the_card_has_left_is_refused()
    {
        var card = await CardAsync(Map);
        var done = (await ListAsync("Done")).Id;
        var review = (await ListAsync("Review")).Id;
        await MoveAsync(card.Id, card.ListId, done, before: null);

        var response = await MoveAsync(card.Id, card.ListId, review, before: null);

        await AssertStatusAsync(HttpStatusCode.Conflict, response);
        Assert.Contains(Map, await TitlesAsync("Done"));
    }

    [Fact]
    public async Task A_move_in_front_of_a_card_that_has_left_the_list_is_refused()
    {
        var card = await CardAsync(Map);
        var done = await ListAsync("Done");
        var elsewhere = await SummaryAsync(Quotes);

        var response = await Alice.PutAsJsonAsync(
            Url($"cards/{card.Id}/position"), new MoveCardRequest(card.ListId, done.Id, elsewhere.Id), Cancel);

        await AssertStatusAsync(HttpStatusCode.Conflict, response);
        Assert.Contains(Map, await TitlesAsync("Backlog"));
    }

    [Fact]
    public async Task A_removed_card_leaves_the_board_and_can_be_restored_to_the_end_of_its_list()
    {
        var card = await CardAsync(Map);

        await AssertStatusAsync(HttpStatusCode.NoContent, await Bob.DeleteAsync(Url($"cards/{card.Id}"), Cancel));

        Assert.Equal([Tool, Quotes], await TitlesAsync("Backlog"));
        var archived = Assert.Single(await GetAsync<List<ArchivedCard>>(Bob, Url("archived-cards")));
        Assert.Equal((card.Id, Map, "Backlog"), (archived.Id, archived.Title, archived.ListName));
        Assert.NotNull((await CardAsync(card.Id)).ArchivedAt);

        await AssertStatusAsync(HttpStatusCode.NoContent, await Bob.PostAsync(Url($"cards/{card.Id}/restore"), null, Cancel));

        Assert.Equal([Tool, Quotes, Map], await TitlesAsync("Backlog"));
        Assert.Empty(await GetAsync<List<ArchivedCard>>(Bob, Url("archived-cards")));
    }

    // So that a save that is under way at the same time is refused.
    [Fact]
    public async Task Removing_a_card_counts_as_a_change_to_it()
    {
        var before = await CardAsync("Design the pricing page");

        await AssertStatusAsync(HttpStatusCode.NoContent, await Alice.DeleteAsync(Url($"cards/{before.Id}"), Cancel));

        Assert.Equal(before.Version + 1, (await CardAsync(before.Id)).Version);
    }

    [Fact]
    public async Task A_removed_card_cannot_be_saved_or_moved()
    {
        var card = await CardAsync(Map);
        await Bob.DeleteAsync(Url($"cards/{card.Id}"), Cancel);

        await AssertStatusAsync(
            HttpStatusCode.Conflict, await SaveAsync(Alice, card.Id, Unchanged(card) with { Title = "Mine" }));
        await AssertStatusAsync(HttpStatusCode.Conflict, await MoveAsync(card.Id, card.ListId, card.ListId, before: null));

        Assert.Equal(Map, (await CardAsync(card.Id)).Title);
    }

    private async Task<HttpResponseMessage> MoveAsync(Guid cardId, Guid from, Guid to, string? before)
    {
        var beforeId = before is null ? (Guid?)null : (await SummaryAsync(before)).Id;
        return await Bob.PutAsJsonAsync(Url($"cards/{cardId}/position"), new MoveCardRequest(from, to, beforeId), Cancel);
    }
}

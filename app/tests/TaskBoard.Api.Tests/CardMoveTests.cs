using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Api.Tests;

/// <summary>Moving a Card as dragging does: into a List, before a Card or at the end.</summary>
public sealed class CardMoveTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Card_lands_before_the_named_Card_of_another_List()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Moving");
        await client.AddCardAsync(board, lists[0].Id, "Staying");
        await client.AddCardAsync(board, lists[1].Id, "First there");
        var second = await client.AddCardAsync(board, lists[1].Id, "Second there");

        var response = await client.MoveCardAsync(board, card.Id, lists[1].Id, second.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Staying"], await client.CardTitlesAsync(board, lists[0].Id));
        Assert.Equal(["First there", "Moving", "Second there"], await client.CardTitlesAsync(board, lists[1].Id));
        Assert.Equal(lists[1].Id, (await client.GetCardAsync(board, card.Id)).ListId);
    }

    [Fact]
    public async Task A_Card_moves_up_and_down_within_its_List()
    {
        var (client, board, lists) = await NewBoardAsync();
        var a = await client.AddCardAsync(board, lists[0].Id, "A");
        var b = await client.AddCardAsync(board, lists[0].Id, "B");
        var c = await client.AddCardAsync(board, lists[0].Id, "C");

        await client.MoveCardAsync(board, c.Id, lists[0].Id, a.Id);
        Assert.Equal(["C", "A", "B"], await client.CardTitlesAsync(board, lists[0].Id));

        await client.MoveCardAsync(board, c.Id, lists[0].Id, b.Id);
        Assert.Equal(["A", "C", "B"], await client.CardTitlesAsync(board, lists[0].Id));

        await client.MoveCardAsync(board, a.Id, lists[0].Id, before: null);
        Assert.Equal(["C", "B", "A"], await client.CardTitlesAsync(board, lists[0].Id));
    }

    [Fact]
    public async Task A_Card_goes_to_the_end_of_a_List_that_is_empty_or_not()
    {
        var (client, board, lists) = await NewBoardAsync();
        var first = await client.AddCardAsync(board, lists[0].Id, "First");
        var second = await client.AddCardAsync(board, lists[0].Id, "Second");

        await client.MoveCardAsync(board, second.Id, lists[1].Id, before: null);
        Assert.Equal(["Second"], await client.CardTitlesAsync(board, lists[1].Id));

        await client.MoveCardAsync(board, first.Id, lists[1].Id, before: null);
        Assert.Equal(["Second", "First"], await client.CardTitlesAsync(board, lists[1].Id));
        Assert.Empty(await client.CardTitlesAsync(board, lists[0].Id));
    }

    [Fact]
    public async Task A_move_before_a_Card_that_has_left_the_List_is_refused_and_changes_nothing()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Moving");
        var gone = await client.AddCardAsync(board, lists[1].Id, "Gone");
        await client.MoveCardAsync(board, gone.Id, lists[0].Id, before: null);

        var response = await client.MoveCardAsync(board, card.Id, lists[1].Id, gone.Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            "The Card you dropped this one above has left that List.",
            (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("detail").GetString());
        Assert.Equal(["Moving", "Gone"], await client.CardTitlesAsync(board, lists[0].Id));
        Assert.Empty(await client.CardTitlesAsync(board, lists[1].Id));
        Assert.Equal(card.Version, (await client.GetCardAsync(board, card.Id)).Version);
    }

    [Fact]
    public async Task A_move_raises_only_the_moved_Cards_version_so_an_open_dialog_cannot_save_over_it()
    {
        var (client, board, lists) = await NewBoardAsync();
        var above = await client.AddCardAsync(board, lists[0].Id, "Above");
        var opened = await client.AddCardAsync(board, lists[0].Id, "Opened");

        // Within the List, where a save would not notice the move by itself. Above is shifted down.
        await client.MoveCardAsync(board, opened.Id, lists[0].Id, above.Id);
        var response = await client.PutCardAsync(board, opened with { Title = "Mine" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(["Opened", "Above"], await client.CardTitlesAsync(board, lists[0].Id));
        Assert.Equal(above.Version, (await client.GetCardAsync(board, above.Id)).Version);
    }

    [Fact]
    public async Task Moves_made_at_the_same_moment_leave_every_List_with_one_order()
    {
        var (client, board, lists) = await NewBoardAsync();
        var cards = new List<CardData>();
        for (var i = 0; i < 10; i++)
        {
            cards.Add(await client.AddCardAsync(board, lists[0].Id, $"{i}"));
        }

        // All to the top, each from further down: every one of them shifts the Cards the others are shifting.
        var responses = await Task.WhenAll(cards.Skip(4).Select(card =>
            client.MoveCardAsync(board, card.Id, lists[0].Id, cards[0].Id)));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NoContent, response.StatusCode));
        var titles = (await client.CardTitlesAsync(board, lists[0].Id)).ToList();
        Assert.Equal(["4", "5", "6", "7", "8", "9"], titles.Take(6).Order());
        Assert.Equal(["0", "1", "2", "3"], titles.Skip(6));
    }

    [Fact]
    public async Task A_Card_is_moved_only_on_its_own_Board_and_only_by_a_Member()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Here");
        var (otherBoard, otherLists) = await client.CreateBoardWithListsAsync("Elsewhere");
        var there = await client.AddCardAsync(otherBoard, otherLists[0].Id, "There");
        var stranger = await app.SignedInClientAsync(await app.CreateUserAsync());

        var responses = new[]
        {
            await stranger.MoveCardAsync(board, card.Id, lists[1].Id, before: null),
            await client.MoveCardAsync(otherBoard, card.Id, otherLists[0].Id, before: null),
            await client.MoveCardAsync(board, card.Id, otherLists[0].Id, before: null),
        };
        var besideAnotherBoards = await client.MoveCardAsync(board, card.Id, lists[1].Id, there.Id);

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(HttpStatusCode.Conflict, besideAnotherBoards.StatusCode);
        Assert.Equal(["Here"], await client.CardTitlesAsync(board, lists[0].Id));
        Assert.Equal(["There"], await client.CardTitlesAsync(otherBoard, otherLists[0].Id));
    }

    [Fact]
    public async Task An_Archived_card_can_be_neither_moved_nor_landed_before()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Card");
        var archived = await client.AddCardAsync(board, lists[1].Id, "Archived");
        await client.ArchiveCardAsync(board, archived.Id);

        var moved = await client.MoveCardAsync(board, archived.Id, lists[0].Id, before: null);
        var beside = await client.MoveCardAsync(board, card.Id, lists[1].Id, archived.Id);

        Assert.Equal(HttpStatusCode.NotFound, moved.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, beside.StatusCode);
        Assert.Equal(["Card"], await client.CardTitlesAsync(board, lists[0].Id));
    }

    [Fact]
    public async Task No_Card_can_be_moved_into_a_removed_List()
    {
        var (client, board, lists) = await NewBoardAsync();
        var card = await client.AddCardAsync(board, lists[0].Id, "Card");
        (await client.DeleteListAsync(board, lists[1].Id)).EnsureSuccessStatusCode();

        var response = await client.MoveCardAsync(board, card.Id, lists[1].Id, before: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["Card"], await client.CardTitlesAsync(board, lists[0].Id));
    }

    private async Task<(HttpClient Client, Guid Board, ListView[] Lists)> NewBoardAsync()
    {
        var client = await app.SignedInClientAsync(await app.CreateUserAsync());
        var (board, lists) = await client.CreateBoardWithListsAsync("To do", "Doing");
        return (client, board, lists);
    }
}

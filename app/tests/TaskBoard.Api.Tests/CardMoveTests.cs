using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class CardMoveTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Member_moves_a_Card_up_and_down_its_List_and_its_version_stays()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, member) = await app.SignInNewUserAsync();
        var board = await owner.CreateBoardAsync();
        await app.AddMemberAsync(board.Id, user);
        var list = await owner.AddListAsync(board.Id);
        var a = await owner.AddCardAsync(board.Id, list.Id, "A");
        var b = await owner.AddCardAsync(board.Id, list.Id, "B");
        var c = await owner.AddCardAsync(board.Id, list.Id, "C");

        var up = await MoveAsync(member, board.Id, c, list.Id, above: a.Id);

        Assert.Equal(HttpStatusCode.NoContent, up.StatusCode);
        Assert.Equal(["C", "A", "B"], await TitlesAsync(owner, board.Id, list.Id));
        Assert.Equal(c, await owner.GetCardAsync(board.Id, c.Id)); // Its version too: an open dialog can still save.

        await MoveAsync(member, board.Id, c, list.Id, above: b.Id);
        Assert.Equal(["A", "C", "B"], await TitlesAsync(owner, board.Id, list.Id));

        await MoveAsync(member, board.Id, a, list.Id, above: null);
        Assert.Equal(["C", "B", "A"], await TitlesAsync(owner, board.Id, list.Id));
        Assert.Equal(a, await owner.GetCardAsync(board.Id, a.Id));
    }

    [Fact]
    public async Task A_Member_moves_a_Card_to_a_place_in_another_List_and_its_version_goes_up()
    {
        var (browser, board, toDo, done) = await NewListsAsync();
        await browser.AddCardAsync(board, toDo, "Stays");
        var moved = await browser.AddCardAsync(board, toDo, "Moved");
        var other = await browser.AddCardAsync(board, toDo, "Later");
        await browser.AddCardAsync(board, done, "Above");
        var below = await browser.AddCardAsync(board, done, "Below");

        var response = await MoveAsync(browser, board, moved, done, above: below.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Stays", "Later"], await TitlesAsync(browser, board, toDo));
        Assert.Equal(["Above", "Moved", "Below"], await TitlesAsync(browser, board, done));
        var after = await browser.GetCardAsync(board, moved.Id);
        Assert.True(after.Version > moved.Version);
        // The Cards around it have only changed place.
        Assert.Equal(other, await browser.GetCardAsync(board, other.Id));
        Assert.Equal(below, await browser.GetCardAsync(board, below.Id));
    }

    [Fact]
    public async Task A_Member_moves_a_Card_into_an_empty_List()
    {
        var (browser, board, toDo, done) = await NewListsAsync();
        var card = await browser.AddCardAsync(board, toDo, "Moved");

        var response = await MoveAsync(browser, board, card, done, above: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await browser.GetCardsAsync(board, toDo));
        Assert.Equal(["Moved"], await TitlesAsync(browser, board, done));
    }

    [Fact]
    public async Task A_drag_of_a_Card_that_someone_else_has_moved_to_another_List_is_refused()
    {
        var (browser, board, toDo, done) = await NewListsAsync();
        var seen = await browser.AddCardAsync(board, toDo, "Card");
        await browser.AddCardAsync(board, toDo, "Other");
        await MoveAsync(browser, board, seen, done, above: null); // By someone else, after the Member looked.

        // Both a reorder of the List the Member saw it in, and a move out of that List.
        foreach (var target in new[] { toDo, done })
        {
            var response = await MoveAsync(browser, board, seen, target, above: null);

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancel);
            Assert.Equal("Someone else has moved this card.", problem.GetProperty("detail").GetString());
        }

        Assert.Equal(["Other"], await TitlesAsync(browser, board, toDo));
        Assert.Equal(["Card"], await TitlesAsync(browser, board, done));
    }

    [Fact]
    public async Task A_drag_still_works_after_someone_else_has_only_edited_the_Card()
    {
        var (browser, board, toDo, done) = await NewListsAsync();
        var seen = await browser.AddCardAsync(board, toDo, "Card");
        await browser.SaveCardAsync(board, seen.Id, SaveCardRequest.From(seen) with { Title = "Edited" });

        var response = await MoveAsync(browser, board, seen, done, above: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Edited"], await TitlesAsync(browser, board, done));
    }

    [Fact]
    public async Task A_Card_cannot_be_moved_to_a_List_of_another_Board()
    {
        var (browser, board, toDo, _) = await NewListsAsync();
        var (stranger, otherBoard, otherList, _) = await NewListsAsync();
        var card = await browser.AddCardAsync(board, toDo, "Card");

        var response = await MoveAsync(browser, board, card, otherList, above: null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(card, await browser.GetCardAsync(board, card.Id));
        Assert.Empty(await stranger.GetCardsAsync(otherBoard, otherList));
    }

    [Fact]
    public async Task Only_a_Member_of_its_Board_can_move_a_Card()
    {
        var (browser, board, toDo, done) = await NewListsAsync();
        var (stranger, otherBoard, otherList, _) = await NewListsAsync();
        var card = await browser.AddCardAsync(board, toDo, "Card");

        var outsider = await MoveAsync(stranger, board, card, done, above: null);
        var throughOwnBoard = await MoveAsync(stranger, otherBoard, card, otherList, above: null);

        Assert.Equal(HttpStatusCode.NotFound, outsider.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, throughOwnBoard.StatusCode);
        Assert.Equal(card, await browser.GetCardAsync(board, card.Id));
    }

    [Fact]
    public async Task Cards_put_into_one_List_at_the_same_moment_each_get_a_position_of_their_own()
    {
        var (browser, board, toDo, done) = await NewListsAsync();

        // Each way in: a drag, the card dialog, adding one, and restoring an Archived card.
        for (var round = 0; round < 5; round++)
        {
            var dragged = await browser.AddCardAsync(board, toDo, "Dragged");
            var alsoDragged = await browser.AddCardAsync(board, toDo, "Also dragged");
            var chosen = await browser.AddCardAsync(board, toDo, "Chosen in the dialog");
            var restored = await browser.AddCardAsync(board, done, "Restored");
            await browser.ArchiveCardAsync(board, restored);

            await Task.WhenAll(
                MoveAsync(browser, board, dragged, done, above: null),
                MoveAsync(browser, board, alsoDragged, done, above: null),
                browser.SaveCardAsync(board, chosen.Id, SaveCardRequest.From(chosen) with { ListId = done }),
                browser.RestoreCardAsync(board, restored.Id),
                browser.PostAsJsonAsync(
                    $"/api/boards/{board}/lists/{done}/cards", new AddCardRequest("Added"), cancel));

            await app.AssertPositionsDifferAsync(board);
        }

        Assert.Equal(25, (await browser.GetCardsAsync(board, done)).Count);
    }

    [Fact]
    public async Task A_drag_still_works_while_other_Cards_of_the_List_are_being_saved()
    {
        var (browser, board, toDo, _) = await NewListsAsync();
        var first = await browser.AddCardAsync(board, toDo, "First");
        await browser.AddCardAsync(board, toDo, "Second");
        var dragged = await browser.AddCardAsync(board, toDo, "Dragged");

        // To the top and back to the bottom, so that each drag changes the neighbour's place.
        for (var round = 0; round < 40; round++)
        {
            var neighbour = await browser.GetCardAsync(board, first.Id);
            var drag = MoveAsync(browser, board, dragged, toDo, above: round % 2 == 0 ? first.Id : null);
            var save = browser.SaveCardAsync(
                board, neighbour.Id, SaveCardRequest.From(neighbour) with { Title = $"First {round}" });

            Assert.Equal(HttpStatusCode.NoContent, (await drag).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await save).StatusCode);
        }
    }

    /// <summary>A drag of the Card, as seen in the List it is in here, to just above another or to the bottom.</summary>
    private Task<HttpResponseMessage> MoveAsync(
        HttpClient browser, Guid boardId, CardDto card, Guid toListId, Guid? above) =>
        browser.PostAsJsonAsync(
            $"/api/boards/{boardId}/cards/{card.Id}/move",
            new MoveCardRequest { FromListId = card.ListId, ToListId = toListId, AboveCardId = above },
            cancel);

    /// <summary>A Board of a new User with two empty Lists.</summary>
    private async Task<(HttpClient Browser, Guid Board, Guid First, Guid Second)> NewListsAsync()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = await browser.CreateBoardAsync();
        var first = await browser.AddListAsync(board.Id, "To do");
        var second = await browser.AddListAsync(board.Id, "Done");
        return (browser, board.Id, first.Id, second.Id);
    }

    private static async Task<IEnumerable<string>> TitlesAsync(HttpClient browser, Guid boardId, Guid listId) =>
        (await browser.GetCardsAsync(boardId, listId)).Select(card => card.Title);
}

using System.Net;
using System.Net.Http.Json;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class ListRemovalTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Member_removes_a_List_without_Cards()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (user, member) = await app.SignInNewUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, user);
        await owner.AddListAsync(board, "To do");
        var doing = await owner.AddListAsync(board, "Doing");

        var response = await member.RemoveListAsync(board, doing.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["To do"], (await owner.GetListsAsync(board)).Select(list => list.Name));
    }

    [Fact]
    public async Task A_List_that_holds_a_Card_cannot_be_removed()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;
        var list = (await browser.AddListAsync(board, "To do")).Id;
        var archived = await browser.AddCardAsync(board, list, "Archived");
        await browser.AddCardAsync(board, list, "Live");
        await browser.ArchiveCardAsync(board, archived);

        var response = await browser.RemoveListAsync(board, list);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(["To do"], (await browser.GetListsAsync(board)).Select(l => l.Name));
    }

    [Fact]
    public async Task A_Removed_list_takes_no_more_changes()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;
        var toDo = (await browser.AddListAsync(board, "To do")).Id;
        var removed = (await browser.AddListAsync(board, "Removed")).Id;
        var card = await browser.AddCardAsync(board, toDo);
        await browser.RemoveListAsync(board, removed);

        var again = await browser.RemoveListAsync(board, removed);
        var rename = await browser.PutAsJsonAsync(
            $"/api/boards/{board}/lists/{removed}", new RenameListRequest("Back"), cancel);
        var add = await browser.PostAsJsonAsync(
            $"/api/boards/{board}/lists/{removed}/cards", new AddCardRequest("Lost"), cancel);
        var save = await browser.SaveCardAsync(board, card.Id, SaveCardRequest.From(card) with { ListId = removed });
        var drag = await browser.PostAsJsonAsync(
            $"/api/boards/{board}/cards/{card.Id}/move",
            new MoveCardRequest { FromListId = toDo, ToListId = removed, AboveCardId = null },
            cancel);

        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, rename.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, save.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, drag.StatusCode);
        Assert.Equal(["To do"], (await browser.GetListsAsync(board)).Select(l => l.Name));
    }

    [Fact]
    public async Task Restoring_a_Card_brings_its_Removed_list_back_as_the_last_List()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;
        var first = await browser.AddListAsync(board, "First");
        await browser.AddListAsync(board, "Second");
        var card = await browser.AddCardAsync(board, first.Id, "Card");
        var other = await browser.AddCardAsync(board, first.Id, "Other");
        await browser.ArchiveCardAsync(board, card);
        await browser.ArchiveCardAsync(board, other);
        await browser.RemoveListAsync(board, first.Id);
        await browser.AddListAsync(board, "Third");

        // The former List is still named while it is removed.
        Assert.All(await browser.GetArchivedCardsAsync(board), a => Assert.Equal("First", a.ListName));
        await browser.RestoreCardAsync(board, card.Id);

        Assert.Equal(["Second", "Third", "First"], (await browser.GetListsAsync(board)).Select(l => l.Name));
        Assert.Equal(["Card"], (await browser.GetCardsAsync(board, first.Id)).Select(c => c.Title));
        Assert.Equal("Other", Assert.Single(await browser.GetArchivedCardsAsync(board)).Title);

        // A second one of its Cards finds the List back already, and leaves it where it is.
        await browser.AddListAsync(board, "Fourth");
        await browser.RestoreCardAsync(board, other.Id);

        Assert.Equal(
            ["Second", "Third", "First", "Fourth"], (await browser.GetListsAsync(board)).Select(l => l.Name));
        Assert.Equal(["Card", "Other"], (await browser.GetCardsAsync(board, first.Id)).Select(c => c.Title));
    }

    [Fact]
    public async Task A_Card_added_as_its_List_is_removed_is_not_lost_from_sight()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;

        for (var attempt = 0; attempt < 40; attempt++)
        {
            var list = (await browser.AddListAsync(board, $"List {attempt}")).Id;

            var add = browser.PostAsJsonAsync(
                $"/api/boards/{board}/lists/{list}/cards", new AddCardRequest("Card"), cancel);
            var remove = browser.RemoveListAsync(board, list);
            await Task.WhenAll(add, remove);

            // Whichever came first: a Card that was accepted is on a List that the Board shows.
            if ((await add).IsSuccessStatusCode)
                Assert.Contains(await browser.GetListsAsync(board), l => l.Id == list);
        }
    }

    [Fact]
    public async Task A_non_Member_cannot_remove_a_List()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;
        var list = (await browser.AddListAsync(board, "To do")).Id;
        var (_, stranger) = await app.SignInNewUserAsync();
        var otherBoard = (await stranger.CreateBoardAsync()).Id;

        var direct = await stranger.RemoveListAsync(board, list);
        var throughOwnBoard = await stranger.RemoveListAsync(otherBoard, list);

        Assert.Equal(HttpStatusCode.NotFound, direct.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, throughOwnBoard.StatusCode);
        Assert.Equal(["To do"], (await browser.GetListsAsync(board)).Select(l => l.Name));
    }
}

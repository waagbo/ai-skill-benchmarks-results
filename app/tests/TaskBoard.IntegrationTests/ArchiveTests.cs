using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class ArchiveTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    private static async Task<(HttpClient Client, BoardDto Board)> SignedInAsync(AppFactory app, string email = "bob@example.test")
    {
        var client = await app.SignInAsync(email);
        return (client, await client.SeededBoardAsync());
    }

    private static Task<HttpResponseMessage> ArchiveAsync(HttpClient client, Guid boardId, CardDto card) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/cards/{card.Id}/archive", new ArchiveCardRequest(card.Version), Ct);

    private static Task<HttpResponseMessage> RestoreAsync(HttpClient client, Guid boardId, Guid cardId, Guid? listId = null) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/cards/{cardId}/restore", new RestoreCardRequest(listId), Ct);

    private static async Task<ArchivedCardDto[]> ArchivedAsync(HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<ArchivedCardDto[]>($"/api/boards/{boardId}/archived-cards", Ct))!;

    private static Task RemoveListAsync(HttpClient client, Guid boardId, Guid listId) =>
        client.DeleteAsync($"/api/boards/{boardId}/lists/{listId}", Ct);

    [Fact]
    public async Task A_removed_card_leaves_the_board_and_is_kept_in_the_archive_newest_first()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);

        var first = await ArchiveAsync(bob, board.Id, board.Card("Write the redirect map"));
        await ArchiveAsync(bob, board.Id, board.Card("Move the blog to the new CMS"));

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        var after = await bob.BoardAsync(board.Id);
        Assert.Equal(["Choose an analytics tool", "Collect customer quotes"], after.Titles("Backlog"));
        var archived = await ArchivedAsync(bob, board.Id);
        Assert.Equal(["Move the blog to the new CMS", "Write the redirect map"], archived.Select(a => a.Card.Title));
        Assert.Equal(("In progress", false), (archived[0].ListName, archived[0].ListRemoved));
        Assert.Equal(9, archived[0].Card.Checklist.Length);
        Assert.Equal(8, await app.QueryAsync(db => db.Cards.CountAsync(Ct)));
    }

    [Fact]
    public async Task A_restored_card_keeps_its_content_and_goes_to_the_end_of_its_list_even_after_a_restart()
    {
        var database = postgres.NewDatabase();
        CardDto before;
        Guid boardId;
        await using (var app = new AppFactory(database))
        {
            var (bob, board) = await SignedInAsync(app);
            (before, boardId) = (board.Card("Design the pricing page"), board.Id);
            await ArchiveAsync(bob, boardId, before);
        }

        await using var restarted = new AppFactory(database);
        var alice = await restarted.SignInAsync("alice@example.test");
        var response = await RestoreAsync(alice, boardId, before.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = await alice.BoardAsync(boardId);
        Assert.Equal(["Move the blog to the new CMS", "Design the pricing page"], after.Titles("In progress"));
        var card = after.Card("Design the pricing page");
        Assert.Equal((before.Description, before.DueDate), (card.Description, card.DueDate));
        Assert.Equal(before.LabelIds, card.LabelIds);
        Assert.Equal(before.AssigneeIds, card.AssigneeIds);
        Assert.Equal(before.Checklist, card.Checklist);
        Assert.Equal(3, card.Version); // archived once, restored once
        Assert.Empty(await ArchivedAsync(alice, boardId));
    }

    [Fact]
    public async Task If_the_list_was_removed_another_one_has_to_be_chosen()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);
        var card = board.Card("Set up the staging environment");
        await ArchiveAsync(bob, board.Id, card);
        await RemoveListAsync(bob, board.Id, card.ListId);
        var listed = Assert.Single(await ArchivedAsync(bob, board.Id));

        var withoutChoice = await RestoreAsync(bob, board.Id, card.Id);
        var withRemovedList = await RestoreAsync(bob, board.Id, card.Id, card.ListId);
        var withChoice = await RestoreAsync(bob, board.Id, card.Id, board.List("Review").Id);

        Assert.Equal(("Done", true), (listed.ListName, listed.ListRemoved));
        Assert.Equal(HttpStatusCode.Conflict, withoutChoice.StatusCode);
        Assert.Contains(CardMessages.ChooseList, await withoutChoice.Content.ReadAsStringAsync(Ct));
        Assert.Equal(HttpStatusCode.Conflict, withRemovedList.StatusCode);
        Assert.Equal(HttpStatusCode.OK, withChoice.StatusCode);
        Assert.Equal(card.Title, (await bob.BoardAsync(board.Id)).Titles("Review")[^1]);
    }

    [Fact]
    public async Task A_board_with_no_lists_needs_one_before_anything_can_be_restored()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);
        foreach (var card in board.Lists.SelectMany(l => l.Cards))
            await ArchiveAsync(bob, board.Id, card);
        foreach (var list in board.Lists)
            await RemoveListAsync(bob, board.Id, list.Id);
        var any = (await ArchivedAsync(bob, board.Id))[0].Card;

        var refused = await RestoreAsync(bob, board.Id, any.Id);
        var list2 = await (await bob.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new ListNameRequest("Again"), Ct))
            .Content.ReadFromJsonAsync<ListDto>(Ct);
        var restored = await RestoreAsync(bob, board.Id, any.Id, list2!.Id);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        Assert.Equal([any.Title], (await bob.BoardAsync(board.Id)).Titles("Again"));
    }

    [Fact]
    public async Task Removing_a_card_someone_else_changed_writes_nothing()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);
        var card = board.Card("Write the redirect map");
        await bob.SaveAsync(board, card, card.Unchanged() with { Title = "Changed meanwhile" });

        var response = await ArchiveAsync(bob, board.Id, card);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(CardMessages.ChangedByOther, await response.Content.ReadAsStringAsync(Ct));
        Assert.Empty(await ArchivedAsync(bob, board.Id));
    }

    [Fact]
    public async Task Removing_twice_and_restoring_a_card_on_the_board_are_refused()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);
        var card = board.Card("Write the redirect map");

        var notArchived = await RestoreAsync(bob, board.Id, card.Id);
        await ArchiveAsync(bob, board.Id, card);
        var again = await ArchiveAsync(bob, board.Id, card);

        Assert.Equal(HttpStatusCode.Conflict, notArchived.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Contains(CardMessages.Archived, await again.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task The_archive_is_out_of_reach_from_outside_the_board()
    {
        await using var app = NewApp();
        var (alice, board) = await SignedInAsync(app, "alice@example.test");
        var card = board.Card("Write the redirect map");
        var carol = await app.SignInAsync("carol@example.test");

        var archive = await ArchiveAsync(carol, board.Id, card);
        var list = await carol.GetAsync($"/api/boards/{board.Id}/archived-cards", Ct);
        await ArchiveAsync(alice, board.Id, card);
        var restore = await RestoreAsync(carol, board.Id, card.Id);

        Assert.All([archive, list, restore], r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }
}

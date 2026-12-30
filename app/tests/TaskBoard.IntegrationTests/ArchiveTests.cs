using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class ArchiveTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_removed_card_is_listed_as_archived_and_comes_back_with_all_its_fields()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo", "Done");
        var added = await app.AddCardAsync(client, lists[0], "Keep me");
        await app.AddCardAsync(client, lists[0], "Other");
        var detail = await BoardAsync(client, board);
        await client.PutAsJsonAsync($"/api/cards/{added.Id}", UpdateCardRequest.From(added) with
        {
            Description = "All of it",
            DueDate = new DateOnly(2027, 1, 2),
            Checklist = [new(null, "item", true)],
            LabelIds = [detail.Labels[2].Id],
            AssigneeIds = [detail.Members[0].UserId],
        }, Ct);
        var full = (await BoardAsync(client, board)).Lists[0].Cards[0];

        var removed = await ArchiveAsync(client, full);

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(["Other"], (await BoardAsync(client, board)).Lists[0].Cards.Select(c => c.Title));
        var archived = Assert.Single(await ArchivedAsync(client, board));
        Assert.Equal(("Keep me", "Todo"), (archived.Title, archived.ListName));
        Assert.Equal([detail.Labels[2].Id], archived.LabelIds);

        var restored = await RestoreAsync(client, archived.Id, archived.Version);

        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        var outcome = (await restored.Content.ReadFromJsonAsync<RestoreOutcome>(Ct))!;
        Assert.Equal(("Todo", false), (outcome.ListName, outcome.FormerListRemoved));
        var cards = (await BoardAsync(client, board)).Lists[0].Cards;
        Assert.Equal(["Other", "Keep me"], cards.Select(c => c.Title));
        var back = cards[1];
        Assert.Equal(("All of it", new DateOnly(2027, 1, 2)), (back.Description, back.DueDate));
        Assert.Equal([("item", true)], back.Checklist.Select(i => (i.Text, i.Done)));
        Assert.Equal(full.LabelIds, back.LabelIds);
        Assert.Equal(full.AssigneeIds, back.AssigneeIds);
        Assert.Empty(await ArchivedAsync(client, board));
    }

    [Fact]
    public async Task With_the_former_list_removed_the_card_goes_to_the_first_list_and_the_user_is_told()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "First", "Second");
        await app.AddCardAsync(client, lists[0], "Resident");
        var card = await app.AddCardAsync(client, lists[1], "Homeless");
        await ArchiveAsync(client, card);
        await client.DeleteAsync($"/api/lists/{lists[1]}", Ct);
        var archived = Assert.Single(await ArchivedAsync(client, board));

        var response = await RestoreAsync(client, archived.Id, archived.Version);

        var outcome = (await response.Content.ReadFromJsonAsync<RestoreOutcome>(Ct))!;
        Assert.Equal(("First", true), (outcome.ListName, outcome.FormerListRemoved));
        Assert.Equal(["Resident", "Homeless"], (await BoardAsync(client, board)).Lists[0].Cards.Select(c => c.Title));
    }

    [Fact]
    public async Task On_a_board_with_no_lists_the_user_is_asked_to_add_one()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Only");
        await ArchiveAsync(client, await app.AddCardAsync(client, lists[0], "Waiting"));
        await client.DeleteAsync($"/api/lists/{lists[0]}", Ct);
        var archived = Assert.Single(await ArchivedAsync(client, board));

        var response = await RestoreAsync(client, archived.Id, archived.Version);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Add a list", await response.Content.ReadAsStringAsync(Ct));
        Assert.Single(await ArchivedAsync(client, board));
    }

    [Fact]
    public async Task Removing_and_restoring_from_an_old_version_change_nothing()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo");
        var opened = await app.AddCardAsync(client, lists[0], "Card");
        await client.PutAsJsonAsync(
            $"/api/cards/{opened.Id}", UpdateCardRequest.From(opened) with { Title = "Changed" }, Ct);

        var staleRemove = await ArchiveAsync(client, opened);

        Assert.Equal(HttpStatusCode.Conflict, staleRemove.StatusCode);
        var current = (await BoardAsync(client, board)).Lists[0].Cards.Single();
        await ArchiveAsync(client, current);
        var archived = Assert.Single(await ArchivedAsync(client, board));
        var staleRestore = await RestoreAsync(client, archived.Id, archived.Version - 1);
        Assert.Equal(HttpStatusCode.Conflict, staleRestore.StatusCode);
        await RestoreAsync(client, archived.Id, archived.Version);
        var twice = await RestoreAsync(client, archived.Id, archived.Version);
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
    }

    [Fact]
    public async Task An_archived_card_stays_in_the_database()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (_, lists) = await app.CreateBoardWithListsAsync(client, "Todo");
        var card = await app.AddCardAsync(client, lists[0], "Card");

        await ArchiveAsync(client, card);

        await using var db = await app.CreateDbContextAsync();
        Assert.NotNull((await db.Cards.AsNoTracking().SingleAsync(c => c.Id == card.Id, Ct)).ArchivedAt);
    }

    private static Task<HttpResponseMessage> ArchiveAsync(HttpClient client, CardDto card) =>
        client.PostAsJsonAsync($"/api/cards/{card.Id}/archive", new CardVersionRequest(card.Version), Ct);

    private static Task<HttpResponseMessage> RestoreAsync(HttpClient client, Guid cardId, int version) =>
        client.PostAsJsonAsync($"/api/cards/{cardId}/restore", new CardVersionRequest(version), Ct);

    private static async Task<List<ArchivedCardDto>> ArchivedAsync(HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<List<ArchivedCardDto>>($"/api/boards/{boardId}/archived-cards", Ct))!;

    private static async Task<BoardDetail> BoardAsync(HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{boardId}", Ct))!;
}

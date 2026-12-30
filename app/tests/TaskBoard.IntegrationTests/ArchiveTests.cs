using System.Net;
using System.Net.Http.Json;

using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class ArchiveTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // The scenario the spec asks for: against a real database a card is saved, archived and restored,
    // and a non-member is refused.
    [Fact]
    public async Task A_card_is_saved_archived_and_restored_and_a_non_member_is_refused()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        using var carol = await app.SignedInAsync(Api.Carol);
        var board = await alice.CreateBoardAsync("Archive");
        var list = await alice.AddListAsync(board.Id, "Work");
        await alice.AddListAsync(board.Id, "Other");
        var id = await alice.AddCardAsync(list, "Card");
        var detail = await alice.BoardAsync(board.Id);
        var opened = (await alice.GetFromJsonAsync<CardDto>($"/api/cards/{id}", Ct))!;
        var edit = SaveCardRequest.From(opened) with
        {
            Description = "Kept",
            DueDate = new DateOnly(2027, 1, 2),
            Checklist = [new(Guid.Empty, "Item", true)],
            LabelIds = [detail.Labels[0].Id],
            AssigneeIds = [detail.Members[0].UserId],
        };
        (await alice.PutAsJsonAsync($"/api/cards/{id}", edit, Ct)).EnsureSuccessStatusCode();

        var stale = await alice.PostAsJsonAsync($"/api/cards/{id}/archive", new ArchiveCardRequest(opened.Version), Ct);
        var outsiderArchive = await carol.PostAsJsonAsync($"/api/cards/{id}/archive", new ArchiveCardRequest(opened.Version + 1), Ct);
        (await alice.PostAsJsonAsync($"/api/cards/{id}/archive", new ArchiveCardRequest(opened.Version + 1), Ct)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, outsiderArchive.StatusCode);
        Assert.Empty((await alice.BoardAsync(board.Id)).Lists[0].Cards);
        var archived = Assert.Single((await alice.GetFromJsonAsync<ArchivedCardDto[]>($"/api/boards/{board.Id}/archived", Ct))!);
        Assert.Equal(("Card", "Work"), (archived.Title, archived.ListName));
        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"/api/boards/{board.Id}/archived", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsync($"/api/cards/{id}/restore", null, Ct)).StatusCode);

        (await alice.DeleteAsync($"/api/lists/{list}", Ct)).EnsureSuccessStatusCode();
        (await alice.PostAsync($"/api/cards/{id}/restore", null, Ct)).EnsureSuccessStatusCode();

        var after = await alice.BoardAsync(board.Id);
        Assert.Equal(["Other", "Work"], after.Lists.Select(l => l.Name));
        var card = Assert.Single(after.Lists[1].Cards);
        Assert.Equal(("Kept", new DateOnly(2027, 1, 2)), (card.Description, card.DueDate!.Value));
        Assert.Equal(("Item", true), (card.Checklist[0].Text, card.Checklist[0].Done));
        Assert.Equal(edit.LabelIds, card.LabelIds);
        Assert.Equal(edit.AssigneeIds, card.AssigneeIds);
    }
}

using System.Net;
using System.Net.Http.Json;

using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class SaveTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Saving_stores_all_fields_and_a_second_save_of_the_old_version_is_refused()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.CreateBoardAsync("Saving");
        var first = await alice.AddListAsync(board.Id, "First");
        var second = await alice.AddListAsync(board.Id, "Second");
        await alice.AddCardAsync(second, "Already there");
        var id = await alice.AddCardAsync(first, "Card");
        var opened = (await alice.GetFromJsonAsync<CardDto>($"/api/cards/{id}", Ct))!;
        var edit = SaveCardRequest.From(opened) with
        {
            ListId = second,
            Title = " New title ",
            Description = "Text",
            DueDate = new DateOnly(2027, 1, 2),
        };

        (await alice.PutAsJsonAsync($"/api/cards/{id}", edit, Ct)).EnsureSuccessStatusCode();
        var stale = await alice.PutAsJsonAsync($"/api/cards/{id}", edit with { Title = "Overwritten" }, Ct);

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var list = (await alice.BoardAsync(board.Id)).Lists[1];
        Assert.Equal(["Already there", "New title"], list.Cards.Select(c => c.Title));
        Assert.Equal("Text", list.Cards[1].Description);
        Assert.Equal(new DateOnly(2027, 1, 2), list.Cards[1].DueDate);
    }

    [Fact]
    public async Task A_card_cannot_be_saved_into_a_removed_list_or_by_a_non_member()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.CreateBoardAsync("Removed target");
        var list = await alice.AddListAsync(board.Id, "List");
        var gone = await alice.AddListAsync(board.Id, "Gone");
        var id = await alice.AddCardAsync(list, "Card");
        var opened = (await alice.GetFromJsonAsync<CardDto>($"/api/cards/{id}", Ct))!;
        (await alice.DeleteAsync($"/api/lists/{gone}", Ct)).EnsureSuccessStatusCode();
        using var carol = await app.SignedInAsync(Api.Carol);

        var removed = await alice.PutAsJsonAsync($"/api/cards/{id}", SaveCardRequest.From(opened) with { ListId = gone }, Ct);
        var outsider = await carol.PutAsJsonAsync($"/api/cards/{id}", SaveCardRequest.From(opened), Ct);

        Assert.Equal(HttpStatusCode.Conflict, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, outsider.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"/api/cards/{id}", Ct)).StatusCode);
    }
}

public sealed class CardLinkSaveTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Only_board_members_and_board_labels_can_be_put_on_a_card()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var seeded = await alice.SeededBoardAsync();
        var board = await alice.CreateBoardAsync("Links");
        var id = await alice.AddCardAsync(await alice.AddListAsync(board.Id, "List"), "Card");
        var detail = await alice.BoardAsync(board.Id);
        var request = SaveCardRequest.From((await alice.GetFromJsonAsync<CardDto>($"/api/cards/{id}", Ct))!);
        var bob = seeded.Members.Single(m => m.Email == Api.Bob).UserId;

        var outsider = await alice.PutAsJsonAsync($"/api/cards/{id}", request with { AssigneeIds = [bob] }, Ct);
        var foreignLabel = await alice.PutAsJsonAsync($"/api/cards/{id}", request with { LabelIds = [seeded.Labels[0].Id] }, Ct);
        var own = await alice.PutAsJsonAsync(
            $"/api/cards/{id}",
            request with { LabelIds = [detail.Labels[0].Id], AssigneeIds = [detail.Members[0].UserId] },
            Ct);

        Assert.Equal(HttpStatusCode.BadRequest, outsider.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, foreignLabel.StatusCode);
        own.EnsureSuccessStatusCode();
        var card = (await alice.BoardAsync(board.Id)).Lists[0].Cards[0];
        Assert.Equal([detail.Labels[0].Id], card.LabelIds);
        Assert.Equal([detail.Members[0].UserId], card.AssigneeIds);
    }
}

using System.Net;
using System.Net.Http.Json;

using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class ListTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task New_lists_and_cards_go_last_and_lists_can_be_renamed()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.CreateBoardAsync("Lists");
        var first = await alice.AddListAsync(board.Id, "First");
        await alice.AddListAsync(board.Id, "Second");
        await alice.AddCardAsync(first, "One");
        await alice.AddCardAsync(first, " Two ");

        (await alice.PutAsJsonAsync($"/api/lists/{first}", new ListNameRequest("Renamed"), Ct)).EnsureSuccessStatusCode();

        var lists = (await alice.BoardAsync(board.Id)).Lists;
        Assert.Equal(["Renamed", "Second"], lists.Select(l => l.Name));
        Assert.Equal(["One", "Two"], lists[0].Cards.Select(c => c.Title));
    }

    [Fact]
    public async Task Blank_and_overlong_names_are_refused()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.CreateBoardAsync("Validation");
        var list = await alice.AddListAsync(board.Id, "List");

        var blank = await alice.PostAsJsonAsync($"/api/lists/{list}/cards", new AddCardRequest(" "), Ct);
        var longName = await alice.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new ListNameRequest(new string('x', 101)), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, longName.StatusCode);
    }

    [Fact]
    public async Task A_non_member_can_change_no_list()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.CreateBoardAsync("Closed");
        var list = await alice.AddListAsync(board.Id, "List");
        using var carol = await app.SignedInAsync(Api.Carol);

        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new ListNameRequest("x"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PutAsJsonAsync($"/api/lists/{list}", new ListNameRequest("x"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsJsonAsync($"/api/lists/{list}/cards", new AddCardRequest("x"), Ct)).StatusCode);
    }
}

public sealed class ListRemovalTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Only_an_empty_list_can_be_removed_and_nothing_can_be_added_to_it_afterwards()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.CreateBoardAsync("Removal");
        var full = await alice.AddListAsync(board.Id, "Full");
        var empty = await alice.AddListAsync(board.Id, "Empty");
        await alice.AddCardAsync(full, "Card");

        var refused = await alice.DeleteAsync($"/api/lists/{full}", Ct);
        (await alice.DeleteAsync($"/api/lists/{empty}", Ct)).EnsureSuccessStatusCode();
        var late = await alice.PostAsJsonAsync($"/api/lists/{empty}/cards", new AddCardRequest("Late"), Ct);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        Assert.Equal(["Full"], (await alice.BoardAsync(board.Id)).Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task A_list_can_be_moved_left()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.CreateBoardAsync("Order");
        await alice.AddListAsync(board.Id, "One");
        var two = await alice.AddListAsync(board.Id, "Two");

        (await alice.PostAsJsonAsync($"/api/lists/{two}/shift", new ShiftListRequest(-1), Ct)).EnsureSuccessStatusCode();

        Assert.Equal(["Two", "One"], (await alice.BoardAsync(board.Id)).Lists.Select(l => l.Name));
    }
}

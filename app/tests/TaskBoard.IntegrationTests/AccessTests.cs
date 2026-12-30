using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

/// <summary>The table under "Roles and access" in the spec, checked by calling the API directly.</summary>
public sealed class AccessTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private const string Bob = "bob@example.test";
    private const string Alice = "alice@example.test";
    private const string Carol = "carol@example.test";

    [Fact]
    public async Task Someone_who_is_not_on_the_board_gets_not_found_from_every_endpoint()
    {
        using var owner = await app.SignInAsync(Bob);
        using var stranger = await app.SignInAsync(Alice);
        var setup = await SetUpAsync(owner);

        foreach (var (name, send) in Everything(setup).Concat(OwnerOnly(setup)))
        {
            var response = await send(stranger);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{name}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task A_member_can_see_the_board_and_change_lists_cards_and_labels()
    {
        using var owner = await app.SignInAsync(Bob);
        using var member = await app.SignInAsync(Alice);
        var setup = await SetUpAsync(owner);
        await AddMemberAsync(owner, setup.Board, Alice);

        foreach (var (name, send) in Everything(setup))
        {
            var response = await send(member);
            Assert.True(response.IsSuccessStatusCode, $"{name}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task A_member_who_is_not_the_owner_cannot_manage_members_or_delete_the_board()
    {
        using var owner = await app.SignInAsync(Bob);
        using var member = await app.SignInAsync(Alice);
        var setup = await SetUpAsync(owner);
        await AddMemberAsync(owner, setup.Board, Alice);

        foreach (var (name, send) in OwnerOnly(setup))
        {
            var response = await send(member);
            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{name}: {response.StatusCode}");
        }

        Assert.Equal(2, (await BoardAsync(owner, setup.Board)).Members.Count);
    }

    [Fact]
    public async Task The_owner_adds_an_existing_user_by_email_and_is_told_why_when_that_fails()
    {
        using var owner = await app.SignInAsync(Bob);
        var board = await app.CreateBoardAsync(owner);
        await using var db = await app.CreateDbContextAsync();
        var newcomer = await app.AddUserAsync(db);

        var added = await AddMemberAsync(owner, board.Id, $"  {newcomer.Email!.ToUpperInvariant()} ");
        var again = await AddMemberAsync(owner, board.Id, newcomer.Email);
        var unknown = await AddMemberAsync(owner, board.Id, "nobody@example.test");
        var removed = await owner.DeleteAsync($"/api/boards/{board.Id}/members/{newcomer.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, added.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Contains("already", await again.Content.ReadAsStringAsync(Ct));
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Contains("No user", await unknown.Content.ReadAsStringAsync(Ct));
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
    }

    [Fact]
    public async Task Removing_a_member_ends_their_access_and_their_assignments()
    {
        using var owner = await app.SignInAsync(Bob);
        using var member = await app.SignInAsync(Alice);
        var setup = await SetUpAsync(owner);
        await AddMemberAsync(owner, setup.Board, Alice);
        var board = await BoardAsync(owner, setup.Board);
        var alice = board.Members.Single(m => m.Email == Alice).UserId;
        var card = board.Lists[0].Cards[0];
        await owner.PutAsJsonAsync($"/api/cards/{card.Id}", UpdateCardRequest.From(card) with { AssigneeIds = [alice] }, Ct);
        var assigned = (await BoardAsync(owner, setup.Board)).Lists[0].Cards[0];

        var response = await owner.DeleteAsync($"/api/boards/{setup.Board}/members/{alice}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await member.GetAsync($"/api/boards/{setup.Board}", Ct)).StatusCode);
        var after = (await BoardAsync(owner, setup.Board)).Lists[0].Cards[0];
        Assert.Empty(after.AssigneeIds);
        // Losing an assignee is a change to the card, so an older copy must not put them back.
        Assert.Equal(assigned.Version + 1, after.Version);
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        using var owner = await app.SignInAsync(Bob);
        var board = await app.CreateBoardAsync(owner);
        var me = (await BoardAsync(owner, board.Id)).Members.Single().UserId;

        var response = await owner.DeleteAsync($"/api/boards/{board.Id}/members/{me}", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Single((await BoardAsync(owner, board.Id)).Members);
    }

    private sealed record Setup(Guid Board, Guid List, Guid EmptyList, Guid Label, CardDto Card, Guid Owner);

    private async Task<Setup> SetUpAsync(HttpClient owner)
    {
        var (board, lists) = await app.CreateBoardWithListsAsync(owner, "Busy", "Empty");
        var card = await app.AddCardAsync(owner, lists[0], "Card");
        var detail = await BoardAsync(owner, board);
        return new Setup(board, lists[0], lists[1], detail.Labels[0].Id, card, detail.Members[0].UserId);
    }

    /// <summary>What every member may do, in an order in which each call can succeed.</summary>
    private static (string Name, Func<HttpClient, Task<HttpResponseMessage>> Send)[] Everything(Setup s) =>
    [
        ("see the board", c => c.GetAsync($"/api/boards/{s.Board}", Ct)),
        ("add list", c => c.PostAsJsonAsync($"/api/boards/{s.Board}/lists", new ListNameRequest("New"), Ct)),
        ("rename list", c => c.PutAsJsonAsync($"/api/lists/{s.List}", new ListNameRequest("Renamed"), Ct)),
        ("move list", c => c.PostAsJsonAsync($"/api/lists/{s.List}/move", new MoveListRequest(1), Ct)),
        ("add card", c => c.PostAsJsonAsync($"/api/lists/{s.List}/cards", new AddCardRequest("New"), Ct)),
        ("save card", c => c.PutAsJsonAsync(
            $"/api/cards/{s.Card.Id}", UpdateCardRequest.From(s.Card) with { Title = "Saved" }, Ct)),
        ("move card", c => c.PostAsJsonAsync(
            $"/api/cards/{s.Card.Id}/move", new MoveCardRequest(s.List, null, s.Card.Version + 1), Ct)),
        ("add label", c => c.PostAsJsonAsync(
            $"/api/boards/{s.Board}/labels", new AddLabelRequest("New", LabelColor.Pink), Ct)),
        ("rename label", c => c.PutAsJsonAsync($"/api/labels/{s.Label}", new RenameLabelRequest("Other"), Ct)),
        ("remove list", c => c.DeleteAsync($"/api/lists/{s.EmptyList}", Ct)),
        ("remove card", c => c.PostAsJsonAsync(
            $"/api/cards/{s.Card.Id}/archive", new CardVersionRequest(s.Card.Version + 2), Ct)),
        ("see archived cards", c => c.GetAsync($"/api/boards/{s.Board}/archived-cards", Ct)),
        ("restore card", c => c.PostAsJsonAsync(
            $"/api/cards/{s.Card.Id}/restore", new CardVersionRequest(s.Card.Version + 3), Ct)),
    ];

    private static (string Name, Func<HttpClient, Task<HttpResponseMessage>> Send)[] OwnerOnly(Setup s) =>
    [
        ("add member", c => c.PostAsJsonAsync($"/api/boards/{s.Board}/members", new AddMemberRequest(Carol), Ct)),
        ("remove member", c => c.DeleteAsync($"/api/boards/{s.Board}/members/{s.Owner}", Ct)),
        ("delete board", c => c.DeleteAsync($"/api/boards/{s.Board}", Ct)),
    ];

    private static Task<HttpResponseMessage> AddMemberAsync(HttpClient client, Guid board, string email) =>
        client.PostAsJsonAsync($"/api/boards/{board}/members", new AddMemberRequest(email), Ct);

    private static async Task<BoardDetail> BoardAsync(HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{boardId}", Ct))!;
}

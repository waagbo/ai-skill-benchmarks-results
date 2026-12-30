using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;
using static TaskBoard.Tests.Api;

namespace TaskBoard.Tests;

public sealed class AccessTests(AppFixture app)
{
    [Theory]
    [InlineData("/api/boards")]
    [InlineData("/api/auth/me")]
    [InlineData("/api/boards/00000000-0000-0000-0000-000000000001")]
    public async Task Nothing_is_readable_without_signing_in(string url)
    {
        var response = await app.Anonymous().GetAsync(url, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_wrong_password_does_not_sign_in()
    {
        var client = app.Anonymous();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(AppFixture.Alice, "nope"), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/boards", Ct)).StatusCode);
    }

    [Fact]
    public async Task Changes_need_the_anti_forgery_header()
    {
        var client = await app.SignInAsync(AppFixture.Alice);
        client.DefaultRequestHeaders.Remove(ApiHeaders.CsrfName);

        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Forged"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Somebody_who_is_not_a_member_can_neither_see_nor_change_a_board()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var boardId = await alice.CreateBoardAsync("Todo");
        var list = (await alice.GetBoardAsync(boardId)).Lists[0];
        var cardId = await alice.AddCardAsync(boardId, list.Id, "Secret");
        var card = await alice.GetCardAsync(boardId, cardId);
        var carol = await app.SignInAsync(AppFixture.Carol);
        var board = $"/api/boards/{boardId}";

        HttpResponseMessage[] responses =
        [
            await carol.GetAsync(board, Ct),
            await carol.GetAsync($"{board}/cards/{cardId}", Ct),
            await carol.GetAsync($"{board}/archived-cards", Ct),
            await carol.PostAsJsonAsync($"{board}/lists", new CreateListRequest("x"), Ct),
            await carol.PutAsJsonAsync($"{board}/lists/{list.Id}", new RenameListRequest("x"), Ct),
            await carol.PostAsJsonAsync($"{board}/lists/{list.Id}/move", new MoveListRequest(0), Ct),
            await carol.PostAsJsonAsync($"{board}/lists/{list.Id}/cards", new CreateCardRequest("x"), Ct),
            await carol.SaveCardAsync(boardId, card),
            await carol.PostAsJsonAsync($"{board}/cards/{cardId}/move", new MoveCardRequest(list.Id, null), Ct),
            await carol.PostAsync($"{board}/cards/{cardId}/archive", null, Ct),
            await carol.PostAsync($"{board}/cards/{cardId}/restore", null, Ct),
            await carol.PostAsJsonAsync($"{board}/labels", new CreateLabelRequest("x", LabelColor.Blue), Ct),
            await carol.PostAsJsonAsync($"{board}/members", new AddMemberRequest(AppFixture.Carol), Ct),
            await carol.DeleteAsync(board, Ct),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.DoesNotContain(await carol.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Ct) ?? [], b => b.Id == boardId);
    }

    [Fact]
    public async Task A_member_of_one_board_cannot_reach_another_boards_things_through_it()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var privateBoard = await alice.CreateBoardAsync("Private");
        var privateList = (await alice.GetBoardAsync(privateBoard)).Lists[0];
        var privateCard = await alice.AddCardAsync(privateBoard, privateList.Id, "Secret");
        var carol = await app.SignInAsync(AppFixture.Carol);
        var ownBoard = await carol.CreateBoardAsync("Mine");
        var ownList = (await carol.GetBoardAsync(ownBoard)).Lists[0];
        var ownCard = await carol.AddCardAsync(ownBoard, ownList.Id, "Mine");
        var board = $"/api/boards/{ownBoard}";

        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"{board}/cards/{privateCard}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await carol.PostAsync($"{board}/cards/{privateCard}/archive", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await carol.PostAsJsonAsync($"{board}/lists/{privateList.Id}/cards", new CreateCardRequest("x"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await carol.PostAsJsonAsync($"{board}/cards/{ownCard}/move", new MoveCardRequest(privateList.Id, null), Ct)).StatusCode);

        var card = await carol.GetCardAsync(ownBoard, ownCard);
        var foreignLabel = (await alice.GetBoardAsync(privateBoard)).Labels[0].Id;
        Assert.Equal(HttpStatusCode.BadRequest,
            (await carol.SaveCardAsync(ownBoard, card with { LabelIds = [foreignLabel] })).StatusCode);
    }

    [Fact]
    public async Task Only_the_owner_manages_members_and_deletes_the_board()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var boardId = await alice.CreateBoardAsync("Todo");
        var members = $"/api/boards/{boardId}/members";
        (await alice.PostAsJsonAsync(members, new AddMemberRequest(AppFixture.Bob), Ct)).EnsureSuccessStatusCode();
        var bob = await app.SignInAsync(AppFixture.Bob);
        var aliceId = (await alice.GetBoardAsync(boardId)).Members.Single(m => m.Role == BoardRole.Owner).UserId;

        Assert.Equal(HttpStatusCode.Forbidden,
            (await bob.PostAsJsonAsync(members, new AddMemberRequest(AppFixture.Carol), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.DeleteAsync($"{members}/{aliceId}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.DeleteAsync($"/api/boards/{boardId}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.DeleteAsync($"{members}/{aliceId}", Ct)).StatusCode);

        // Everything else is open to members.
        Assert.True((await bob.PostAsJsonAsync($"/api/boards/{boardId}/lists", new CreateListRequest("Bob's"), Ct))
            .IsSuccessStatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await alice.DeleteAsync($"/api/boards/{boardId}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.GetAsync($"/api/boards/{boardId}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{boardId}", Ct)).StatusCode);
    }

    [Fact]
    public async Task A_removed_member_loses_access_and_gets_the_assignments_back_when_added_again()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var boardId = await alice.CreateBoardAsync("Todo");
        var members = $"/api/boards/{boardId}/members";
        (await alice.PostAsJsonAsync(members, new AddMemberRequest(AppFixture.Bob), Ct)).EnsureSuccessStatusCode();
        var bobId = (await alice.GetBoardAsync(boardId)).Members.Single(m => m.Email == AppFixture.Bob).UserId;
        var listId = (await alice.GetBoardAsync(boardId)).Lists[0].Id;
        var cardId = await alice.AddCardAsync(boardId, listId, "Bob's card");
        var card = await alice.GetCardAsync(boardId, cardId);
        (await alice.SaveCardAsync(boardId, card with { AssigneeIds = [bobId] })).EnsureSuccessStatusCode();
        var bob = await app.SignInAsync(AppFixture.Bob);

        (await alice.DeleteAsync($"{members}/{bobId}", Ct)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{boardId}", Ct)).StatusCode);
        card = await alice.GetCardAsync(boardId, cardId);
        Assert.Empty(card.AssigneeIds);
        (await alice.SaveCardAsync(boardId, card with { Title = "Edited meanwhile" })).EnsureSuccessStatusCode();

        (await alice.PostAsJsonAsync(members, new AddMemberRequest(AppFixture.Bob), Ct)).EnsureSuccessStatusCode();
        Assert.Equal([bobId], (await alice.GetCardAsync(boardId, cardId)).AssigneeIds);
    }
}

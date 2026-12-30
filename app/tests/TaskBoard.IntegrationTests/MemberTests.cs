using System.Net;
using System.Net.Http.Json;

using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class MemberTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_owner_adds_and_removes_members_and_removal_unassigns_them()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        using var carol = await app.SignedInAsync(Api.Carol);
        var board = await alice.CreateBoardAsync("Members");
        var members = $"/api/boards/{board.Id}/members";
        var id = await alice.AddCardAsync(await alice.AddListAsync(board.Id, "List"), "Card");

        (await alice.PostAsJsonAsync(members, new AddMemberRequest(" CAROL@example.test "), Ct)).EnsureSuccessStatusCode();
        var again = await alice.PostAsJsonAsync(members, new AddMemberRequest(Api.Carol), Ct);
        var unknown = await alice.PostAsJsonAsync(members, new AddMemberRequest("nobody@example.test"), Ct);
        var carolId = (await alice.BoardAsync(board.Id)).Members.Single(m => m.Email == Api.Carol).UserId;
        var opened = (await alice.GetFromJsonAsync<CardDto>($"/api/cards/{id}", Ct))!;
        (await carol.PutAsJsonAsync($"/api/cards/{id}", SaveCardRequest.From(opened) with { AssigneeIds = [carolId] }, Ct)).EnsureSuccessStatusCode();
        var assigned = (await alice.BoardAsync(board.Id)).Lists[0].Cards[0];
        (await alice.DeleteAsync($"{members}/{carolId}", Ct)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        var card = (await alice.BoardAsync(board.Id)).Lists[0].Cards[0];
        Assert.Empty(card.AssigneeIds);
        Assert.Equal(assigned.Version + 1, card.Version);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"/api/boards/{board.Id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task A_member_cannot_manage_members_and_nobody_removes_the_owner()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        using var bob = await app.SignedInAsync(Api.Bob);
        var board = await alice.SeededBoardAsync();
        var members = $"/api/boards/{board.Id}/members";
        var owner = board.Members.Single(m => m.Role == BoardRole.Owner).UserId;

        Assert.Equal(HttpStatusCode.Forbidden, (await bob.PostAsJsonAsync(members, new AddMemberRequest(Api.Carol), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.DeleteAsync($"{members}/{owner}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await alice.DeleteAsync($"{members}/{owner}", Ct)).StatusCode);
    }
}

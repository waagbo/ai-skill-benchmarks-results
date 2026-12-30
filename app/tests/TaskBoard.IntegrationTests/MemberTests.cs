using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class MemberTests(AppFixture app)
{
    [Fact]
    public async Task The_owner_adds_an_existing_user_by_email()
    {
        var (alice, board) = await ArrangeAsync("Adding people");
        var bob = await app.SignInAsync(AppFixture.Bob);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{board.Id}")).StatusCode);

        (await alice.AddMemberAsync(board.Id, " BOB@example.test ")).EnsureSuccessStatusCode();

        Assert.False((await bob.BoardAsync(board.Id)).IsOwner);
    }

    [Theory]
    [InlineData("nobody@example.test", "There is no user with that email address.")]
    [InlineData(AppFixture.Alice, "That person is already a member.")]
    public async Task Unknown_addresses_and_members_get_a_clear_message(string email, string message)
    {
        var (alice, board) = await ArrangeAsync("Messages " + email);

        var response = await alice.AddMemberAsync(board.Id, email);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, (await response.Content.ReadFromJsonAsync<ApiError>())!.Message);
    }

    [Fact]
    public async Task A_member_cannot_manage_members()
    {
        var (alice, board) = await ArrangeAsync("Member limits");
        (await alice.AddMemberAsync(board.Id, AppFixture.Bob)).EnsureSuccessStatusCode();
        var bob = await app.SignInAsync(AppFixture.Bob);
        var owner = board.Members.Single().Id;

        var add = await bob.AddMemberAsync(board.Id, AppFixture.Carol);
        var remove = await bob.DeleteAsync($"/api/boards/{board.Id}/members/{owner}");

        Assert.Equal(HttpStatusCode.Forbidden, add.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, remove.StatusCode);
        Assert.Equal(2, (await alice.BoardAsync(board.Id)).Members.Count);
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        var (alice, board) = await ArrangeAsync("Owner stays");

        var response = await alice.DeleteAsync($"/api/boards/{board.Id}/members/{board.Members.Single().Id}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Single((await alice.BoardAsync(board.Id)).Members);
    }

    [Fact]
    public async Task Removing_a_member_unassigns_them_everywhere_and_shuts_them_out()
    {
        var (alice, board) = await ArrangeAsync("Removal", "on board", "archived");
        (await alice.AddMemberAsync(board.Id, AppFixture.Bob)).EnsureSuccessStatusCode();
        var bobId = (await alice.BoardAsync(board.Id)).Members.Single(m => !m.IsOwner).Id;
        var list = board.Lists[0].Id;
        foreach (var card in board.Lists[0].Cards)
            (await alice.SaveAsync(board.Id, card, card.Edit(list) with { AssigneeIds = [bobId] })).EnsureSuccessStatusCode();
        var cards = (await alice.BoardAsync(board.Id)).Lists[0].Cards;
        (await alice.ArchiveAsync(board.Id, cards[1])).EnsureSuccessStatusCode();
        var bob = await app.SignInAsync(AppFixture.Bob);

        (await alice.DeleteAsync($"/api/boards/{board.Id}/members/{bobId}")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{board.Id}")).StatusCode);
        var onBoard = (await alice.BoardAsync(board.Id)).Lists[0].Cards.Single();
        Assert.Empty(onBoard.AssigneeIds);
        Assert.Empty((await alice.ArchivedAsync(board.Id)).Single().Card.AssigneeIds);
        // Unassigning changed the card, so an older copy is stale.
        Assert.Equal(HttpStatusCode.Conflict, (await alice.SaveAsync(board.Id, cards[0], cards[0].Edit(list))).StatusCode);
    }

    private async Task<(HttpClient, BoardDto)> ArrangeAsync(string name, params string[] cards)
    {
        var client = await app.SignInAsync(AppFixture.Alice);
        var board = await client.CreateBoardAsync(name);
        var list = await client.AddListAsync(board.Id, "Todo");
        foreach (var card in cards)
            await client.AddCardAsync(board.Id, list, card);
        return (client, await client.BoardAsync(board.Id));
    }
}

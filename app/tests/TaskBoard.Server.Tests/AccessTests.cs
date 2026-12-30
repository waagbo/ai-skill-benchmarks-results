using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Server.Tests;

public class AccessTests(ServerFixture server)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Someone_who_is_not_a_member_gets_404_from_every_board_endpoint()
    {
        var board = await TestBoard.Create(server, "Backlog");
        var carol = await server.SignIn("carol");
        var routes = SignInTests.ApiRoutes(server, board.Id)
            .Where(r => r.Url.StartsWith(board.Url, StringComparison.Ordinal))
            .ToList();

        Assert.True(routes.Count >= 15, $"Only found {routes.Count} routes.");
        foreach (var (method, url) in routes)
        {
            // A body that each endpoint accepts, so that the answer comes from the membership check.
            var body = new
            {
                name = "x",
                title = "x",
                email = "carol@example.test",
                color = "Blue",
                position = 0,
                onCardId = (Guid?)null,
                listId = Guid.NewGuid(),
                description = "",
                dueDate = (string?)null,
                labelIds = Array.Empty<Guid>(),
                assigneeIds = Array.Empty<Guid>(),
                checklist = Array.Empty<object>(),
                moveToListId = (Guid?)null,
                version = 0,
            };
            var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(body) };
            var response = await carol.SendAsync(request, Ct);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{method} {url} gave {(int)response.StatusCode}");
        }

        Assert.DoesNotContain(await TestBoard.Body<List<BoardSummaryDto>>(await carol.GetAsync("/api/boards", Ct)), b => b.Id == board.Id);
    }

    [Fact]
    public async Task A_member_can_work_on_the_board_but_not_manage_it()
    {
        var board = await TestBoard.Create(server, "Backlog");
        var alice = (await board.Read()).Members.Single();
        await board.AddMember("bob");
        var bob = await server.SignIn("bob");

        var listId = await board.ListId("Backlog");
        await TestBoard.Body<CardSummaryDto>(
            await bob.PostAsJsonAsync($"{board.Url}/lists/{listId}/cards", new CreateCardRequest("Bob's card"), Ct));

        TestBoard.AssertStatus(HttpStatusCode.Forbidden,
            await bob.PostAsJsonAsync($"{board.Url}/members", new AddMemberRequest("carol@example.test"), Ct));
        TestBoard.AssertStatus(HttpStatusCode.Forbidden, await bob.DeleteAsync($"{board.Url}/members/{alice.Id}", Ct));
        TestBoard.AssertStatus(HttpStatusCode.Forbidden, await bob.DeleteAsync(board.Url, Ct));
        Assert.Equal(2, (await board.Read()).Members.Count);
    }

    [Fact]
    public async Task An_id_from_another_board_is_of_no_use()
    {
        var mine = await TestBoard.Create(server, "Mine");
        var other = await TestBoard.Create(server, "Theirs");
        var myCard = await mine.AddCard("Mine", "My card");
        var theirCard = await other.AddCard("Theirs", "Their card");
        var theirList = await other.ListId("Theirs");
        var theirLabel = await other.AddLabel("Theirs");
        var client = mine.Owner;

        TestBoard.AssertStatus(HttpStatusCode.NotFound, await client.GetAsync($"{mine.Url}/cards/{theirCard}", Ct));
        TestBoard.AssertStatus(HttpStatusCode.NotFound, await client.DeleteAsync($"{mine.Url}/cards/{theirCard}", Ct));
        TestBoard.AssertStatus(HttpStatusCode.NotFound,
            await client.PutAsJsonAsync($"{mine.Url}/lists/{theirList}", new RenameListRequest("Taken"), Ct));
        TestBoard.AssertStatus(HttpStatusCode.NotFound,
            await client.PostAsJsonAsync($"{mine.Url}/lists/{theirList}/cards", new CreateCardRequest("Planted"), Ct));
        TestBoard.AssertStatus(HttpStatusCode.NotFound,
            await client.PutAsJsonAsync($"{mine.Url}/labels/{theirLabel.Id}", new RenameLabelRequest("Taken"), Ct));
        TestBoard.AssertStatus(HttpStatusCode.BadRequest,
            await client.PostAsJsonAsync($"{mine.Url}/cards/{myCard}/move", new MoveCardRequest(theirList, null), Ct));

        var card = await mine.Card(myCard);
        TestBoard.AssertStatus(HttpStatusCode.BadRequest,
            await mine.Update(myCard, TestBoard.Unchanged(card) with { MoveToListId = theirList }));
        TestBoard.AssertStatus(HttpStatusCode.BadRequest,
            await mine.Update(myCard, TestBoard.Unchanged(card) with { LabelIds = [theirLabel.Id] }));
        TestBoard.AssertStatus(HttpStatusCode.BadRequest,
            await mine.Update(myCard, TestBoard.Unchanged(card) with { Checklist = [new(Guid.NewGuid(), "Not mine", true)] }));

        Assert.Equal("Theirs: Their card", await other.Layout());
    }

    [Fact]
    public async Task Only_members_can_be_assigned()
    {
        var board = await TestBoard.Create(server, "Backlog");
        var card = await board.Card(await board.AddCard("Backlog", "Task"));
        var carol = await server.SignIn("carol");
        var carolId = (await TestBoard.Body<UserDto>(await carol.GetAsync("/api/auth/me", Ct))).Id;

        var response = await board.Update(card.Id, TestBoard.Unchanged(card) with { AssigneeIds = [carolId] });

        TestBoard.AssertStatus(HttpStatusCode.BadRequest, response);
    }

    [Fact]
    public async Task The_owner_adds_members_by_the_address_of_an_existing_user()
    {
        var board = await TestBoard.Create(server);
        var url = $"{board.Url}/members";

        var added = await TestBoard.Body<MemberDto>(
            await board.Owner.PostAsJsonAsync(url, new AddMemberRequest("  CAROL@example.test "), Ct));
        Assert.Equal("Carol Dahl", added.Name);
        Assert.Equal(BoardRole.Member, added.Role);

        TestBoard.AssertStatus(HttpStatusCode.BadRequest,
            await board.Owner.PostAsJsonAsync(url, new AddMemberRequest("carol@example.test"), Ct));
        TestBoard.AssertStatus(HttpStatusCode.BadRequest,
            await board.Owner.PostAsJsonAsync(url, new AddMemberRequest("nobody@example.test"), Ct));
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        var board = await TestBoard.Create(server);
        var owner = (await board.Read()).Members.Single();

        TestBoard.AssertStatus(HttpStatusCode.BadRequest, await board.Owner.DeleteAsync($"{board.Url}/members/{owner.Id}", Ct));
    }

    [Fact]
    public async Task A_removed_member_loses_access_and_gets_the_assignments_back_on_return()
    {
        var board = await TestBoard.Create(server, "Backlog");
        var bob = await board.AddMember("bob");
        var bobClient = await server.SignIn("bob");
        var cardId = await board.AddCard("Backlog", "Task");
        var card = await board.Card(cardId);
        TestBoard.AssertStatus(HttpStatusCode.NoContent,
            await board.Update(cardId, TestBoard.Unchanged(card) with { AssigneeIds = [bob.Id] }));

        TestBoard.AssertStatus(HttpStatusCode.NoContent, await board.Owner.DeleteAsync($"{board.Url}/members/{bob.Id}", Ct));

        TestBoard.AssertStatus(HttpStatusCode.NotFound, await bobClient.GetAsync(board.Url, Ct));
        card = await board.Card(cardId);
        Assert.Empty(card.AssigneeIds);
        // Saving the card while Bob is away must not lose the assignment.
        TestBoard.AssertStatus(HttpStatusCode.NoContent,
            await board.Update(cardId, TestBoard.Unchanged(card) with { Title = "Renamed task" }));

        await board.AddMember("bob");
        Assert.Equal([bob.Id], (await board.Card(cardId)).AssigneeIds);
    }

    [Fact]
    public async Task A_card_opened_before_a_member_was_removed_can_still_be_saved()
    {
        var board = await TestBoard.Create(server, "Backlog");
        var bob = await board.AddMember("bob");
        var cardId = await board.AddCard("Backlog", "Task");
        var card = await board.Card(cardId);
        await board.Update(cardId, TestBoard.Unchanged(card) with { AssigneeIds = [bob.Id] });
        var opened = await board.Card(cardId);
        await board.Owner.DeleteAsync($"{board.Url}/members/{bob.Id}", Ct);

        var response = await board.Update(cardId, TestBoard.Unchanged(opened) with { Title = "Renamed" });

        TestBoard.AssertStatus(HttpStatusCode.NoContent, response);
        Assert.Empty((await board.Card(cardId)).AssigneeIds);
    }

    [Fact]
    public async Task A_deleted_board_is_hidden_until_its_owner_restores_it()
    {
        var board = await TestBoard.Create(server, "Backlog");
        await board.AddCard("Backlog", "Kept");
        await board.AddMember("bob");
        var bob = await server.SignIn("bob");

        TestBoard.AssertStatus(HttpStatusCode.NoContent, await board.Owner.DeleteAsync(board.Url, Ct));

        TestBoard.AssertStatus(HttpStatusCode.NotFound, await board.Owner.GetAsync(board.Url, Ct));
        TestBoard.AssertStatus(HttpStatusCode.NotFound, await bob.GetAsync(board.Url, Ct));
        Assert.DoesNotContain(await TestBoard.Body<List<DeletedBoardDto>>(await bob.GetAsync("/api/deleted-boards", Ct)), b => b.Id == board.Id);
        TestBoard.AssertStatus(HttpStatusCode.NotFound, await bob.PostAsync($"/api/deleted-boards/{board.Id}/restore", null, Ct));
        Assert.Contains(await TestBoard.Body<List<DeletedBoardDto>>(await board.Owner.GetAsync("/api/deleted-boards", Ct)), b => b.Id == board.Id);

        TestBoard.AssertStatus(HttpStatusCode.NoContent, await board.Owner.PostAsync($"/api/deleted-boards/{board.Id}/restore", null, Ct));

        Assert.Equal("Backlog: Kept", await board.Layout());
        Assert.Equal(2, (await board.Read()).Members.Count);
    }
}

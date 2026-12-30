using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

[Collection(AppCollection.Name)]
public sealed class AccessTests(AppFixture app)
{
    // Every route is taken from the application itself, so a new one cannot slip past these tests.
    private List<(HttpMethod Method, string Pattern)> ApiRoutes()
    {
        var routes = app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api/", StringComparison.Ordinal))
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods
                .Select(method => (new HttpMethod(method), e.RoutePattern.RawText!)) ?? [])
            .ToList();

        Assert.True(routes.Count >= 15, $"Expected the whole API, found {routes.Count} routes.");
        return routes;
    }

    private static HttpRequestMessage Request(HttpMethod method, string pattern, Guid boardId)
    {
        var uri = pattern.Replace("{boardId:guid}", boardId.ToString());
        foreach (var parameter in new[] { "{listId:guid}", "{cardId:guid}", "{labelId:guid}", "{userId:guid}" })
        {
            uri = uri.Replace(parameter, Guid.NewGuid().ToString());
        }

        // A body every request model accepts, so the answer is about access and not about a bad request.
        var body = new
        {
            name = "x", title = "x", email = AppFixture.Carol, color = 0, position = 0, version = 0,
            listId = Guid.NewGuid(), beforeCardId = (Guid?)null, description = "", dueDate = (DateOnly?)null,
            labelIds = Array.Empty<Guid>(), assigneeIds = Array.Empty<Guid>(), checklist = Array.Empty<object>(),
            password = "x",
        };

        return new HttpRequestMessage(method, uri)
        {
            Content = method == HttpMethod.Get ? null : JsonContent.Create(body),
        };
    }

    private async Task<Guid> SeededBoardAsync()
    {
        using var alice = await app.SignedInAsync(AppFixture.Alice);
        var boards = await alice.GetFromJsonAsync<List<BoardSummaryDto>>("api/boards");
        return boards!.Single(b => b.Name == "Website relaunch").Id;
    }

    [Fact]
    public async Task Nothing_but_signing_in_is_open_to_anonymous_users()
    {
        using var client = app.Anonymous();
        var board = await SeededBoardAsync();

        foreach (var (method, pattern) in ApiRoutes().Where(r => r.Pattern != "/api/auth/login"))
        {
            var status = await client.SendAsync(Request(method, pattern, board)).StatusAsync();
            Assert.True(status == HttpStatusCode.Unauthorized, $"{method} {pattern} answered {status}");
        }
    }

    [Fact]
    public async Task A_board_does_not_exist_for_someone_who_is_not_a_member()
    {
        using var carol = await app.SignedInAsync(AppFixture.Carol);
        var board = await SeededBoardAsync();

        foreach (var (method, pattern) in ApiRoutes().Where(r => r.Pattern.Contains("{boardId")))
        {
            var status = await carol.SendAsync(Request(method, pattern, board)).StatusAsync();
            Assert.True(status == HttpStatusCode.NotFound, $"{method} {pattern} answered {status}");
        }

        var boards = await carol.GetFromJsonAsync<List<BoardSummaryDto>>("api/boards");
        Assert.DoesNotContain(boards!, b => b.Id == board);
    }

    [Fact]
    public async Task Only_the_owner_manages_members_and_deletes_the_board()
    {
        using var bob = await app.SignedInAsync(AppFixture.Bob);
        var board = await SeededBoardAsync();
        var owner = (await bob.BoardAsync(board)).Members.Single(m => m.Role == BoardRole.Owner);

        Assert.Equal(HttpStatusCode.Forbidden, await bob.PostAsJsonAsync(
            $"api/boards/{board}/members", new AddMemberRequest(AppFixture.Carol)).StatusAsync());
        Assert.Equal(HttpStatusCode.Forbidden,
            await bob.DeleteAsync($"api/boards/{board}/members/{owner.Id}").StatusAsync());
        Assert.Equal(HttpStatusCode.Forbidden, await bob.DeleteAsync($"api/boards/{board}").StatusAsync());
    }

    [Fact]
    public async Task The_owner_adds_an_existing_user_and_removing_them_unassigns_their_cards()
    {
        using var alice = await app.SignedInAsync(AppFixture.Alice);
        using var carol = await app.SignedInAsync(AppFixture.Carol);
        var board = await alice.CreateBoardAsync();
        var list = await alice.CreateListAsync(board, "To do");
        var card = await alice.CreateCardAsync(board, list, "Card");

        Assert.Equal(HttpStatusCode.BadRequest, await alice.PostAsJsonAsync(
            $"api/boards/{board}/members", new AddMemberRequest("nobody@example.test")).StatusAsync());
        Assert.Equal(HttpStatusCode.NoContent, await alice.PostAsJsonAsync(
            $"api/boards/{board}/members", new AddMemberRequest(" CAROL@example.test ")).StatusAsync());
        Assert.Equal(HttpStatusCode.Conflict, await alice.PostAsJsonAsync(
            $"api/boards/{board}/members", new AddMemberRequest(AppFixture.Carol)).StatusAsync());

        var members = (await carol.BoardAsync(board)).Members;
        var carolId = members.Single(m => m.Email == AppFixture.Carol).Id;
        var update = (await alice.CardAsync(board, card)).ToUpdate() with { AssigneeIds = [carolId] };
        Assert.Equal(HttpStatusCode.NoContent,
            await alice.PutAsJsonAsync($"api/boards/{board}/cards/{card}", update).StatusAsync());

        Assert.Equal(HttpStatusCode.NoContent,
            await alice.DeleteAsync($"api/boards/{board}/members/{carolId}").StatusAsync());

        Assert.Equal(HttpStatusCode.NotFound, await carol.GetAsync($"api/boards/{board}").StatusAsync());
        Assert.Empty((await alice.CardAsync(board, card)).AssigneeIds);

        var ownerId = members.Single(m => m.Role == BoardRole.Owner).Id;
        Assert.Equal(HttpStatusCode.BadRequest,
            await alice.DeleteAsync($"api/boards/{board}/members/{ownerId}").StatusAsync());
    }

    [Fact]
    public async Task Ids_from_another_board_are_refused()
    {
        using var alice = await app.SignedInAsync(AppFixture.Alice);
        using var carol = await app.SignedInAsync(AppFixture.Carol);

        var theirs = await alice.CreateBoardAsync("Alice only");
        var theirList = await alice.CreateListAsync(theirs, "List");
        var theirCard = await alice.CreateCardAsync(theirs, theirList, "Secret");
        var theirLabel = (await alice.BoardAsync(theirs)).Labels[0].Id;

        var mine = await carol.CreateBoardAsync("Carol only");
        var myList = await carol.CreateListAsync(mine, "List");
        var myCard = await carol.CreateCardAsync(mine, myList, "Mine");
        var url = $"api/boards/{mine}";

        Assert.Equal(HttpStatusCode.NotFound, await carol.GetAsync($"{url}/cards/{theirCard}").StatusAsync());
        Assert.Equal(HttpStatusCode.NotFound, await carol.DeleteAsync($"{url}/cards/{theirCard}").StatusAsync());
        Assert.Equal(HttpStatusCode.NotFound, await carol.PutAsJsonAsync(
            $"{url}/lists/{theirList}", new RenameListRequest("Taken")).StatusAsync());
        Assert.Equal(HttpStatusCode.NotFound, await carol.PostAsJsonAsync(
            $"{url}/lists/{theirList}/cards", new CreateCardRequest("Intruder")).StatusAsync());
        Assert.Equal(HttpStatusCode.NotFound, await carol.PostAsJsonAsync(
            $"{url}/cards/{myCard}/move", new MoveCardRequest(theirList, null)).StatusAsync());
        Assert.Equal(HttpStatusCode.NotFound, await carol.PutAsJsonAsync(
            $"{url}/labels/{theirLabel}", new RenameLabelRequest("Taken")).StatusAsync());

        var draft = (await carol.CardAsync(mine, myCard)).ToUpdate();
        var aliceId = (await alice.BoardAsync(theirs)).Members[0].Id;
        foreach (var forged in new[]
        {
            draft with { ListId = theirList },
            draft with { LabelIds = [theirLabel] },
            draft with { AssigneeIds = [aliceId] },
        })
        {
            Assert.Equal(HttpStatusCode.BadRequest,
                await carol.PutAsJsonAsync($"{url}/cards/{myCard}", forged).StatusAsync());
        }

        Assert.Equal("Secret", (await alice.CardAsync(theirs, theirCard)).Title);
    }

    [Fact]
    public async Task A_change_without_the_request_header_is_refused()
    {
        using var client = app.CreateClient();

        var status = await client.PostAsJsonAsync(
            "api/auth/login", new LoginRequest(AppFixture.Alice, "Passw0rd!")).StatusAsync();

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Theory]
    [InlineData(AppFixture.Alice, "wrong")]
    [InlineData("nobody@example.test", "Passw0rd!")]
    public async Task Wrong_credentials_do_not_sign_in(string email, string password)
    {
        using var client = app.Anonymous();

        var status = await client.PostAsJsonAsync("api/auth/login", new LoginRequest(email, password)).StatusAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, status);
        Assert.Equal(HttpStatusCode.Unauthorized, await client.GetAsync("api/auth/me").StatusAsync());
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        using var client = await app.SignedInAsync(AppFixture.Alice);
        Assert.Equal(HttpStatusCode.OK, await client.GetAsync("api/auth/me").StatusAsync());

        await client.PostAsync("api/auth/logout", null);

        Assert.Equal(HttpStatusCode.Unauthorized, await client.GetAsync("api/boards").StatusAsync());
    }
}

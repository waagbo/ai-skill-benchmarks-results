using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

/// <summary>Who may see and change what.</summary>
public sealed class AccessTests(AppFixture fixture)
{
    /// <summary>Every API route the server has, read from the server, so a new one is tested without being listed here.</summary>
    private IEnumerable<(HttpMethod Method, string Path)> ApiRoutes(Guid boardId) =>
        from endpoint in fixture.App.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
        let pattern = "/" + endpoint.RoutePattern.RawText!.TrimStart('/').TrimEnd('/')
        where pattern.StartsWith("/api/", StringComparison.Ordinal) && !pattern.Contains("**", StringComparison.Ordinal)
        from method in endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods
        let path = string.Join('/', pattern.Split('/').Select(part =>
            part == "{boardId:guid}" ? boardId.ToString() : part.StartsWith('{') ? Guid.NewGuid().ToString() : part))
        select (new HttpMethod(method), path);

    private static HttpRequestMessage Request(HttpMethod method, string path) => new(method, path)
    {
        Content = method == HttpMethod.Get || method == HttpMethod.Delete
            ? null
            : JsonContent.Create(new { name = "x", title = "x", email = "carol@example.test", index = 0, listId = Guid.NewGuid() }),
    };

    [Fact]
    public async Task Without_signing_in_every_API_route_answers_401()
    {
        var client = AppFixture.Anonymous(fixture.App);
        var routes = ApiRoutes(Guid.NewGuid()).Where(r => r.Path != "/api/auth/login").ToList();
        Assert.True(routes.Count >= 18, $"Only {routes.Count} routes were found.");

        foreach (var (method, path) in routes)
        {
            var response = await client.SendAsync(Request(method, path), TestContext.Current.CancellationToken);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {path} answered {(int)response.StatusCode}");
        }
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_gets_404_on_every_route_of_a_board_and_changes_nothing()
    {
        var alice = await fixture.AliceAsync();
        var board = await TestBoard.CreateAsync(alice);
        await board.AddCardAsync(await board.AddListAsync("To do"), "Secret");
        var carol = await fixture.CarolAsync();
        var routes = ApiRoutes(board.Id).Where(r => r.Path.Contains(board.Id.ToString(), StringComparison.Ordinal)).ToList();
        Assert.True(routes.Count >= 13, $"Only {routes.Count} board routes were found.");

        foreach (var (method, path) in routes)
        {
            var response = await carol.SendAsync(Request(method, path), TestContext.Current.CancellationToken);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{method} {path} answered {(int)response.StatusCode}");
        }

        var boards = await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", TestContext.Current.CancellationToken);
        Assert.DoesNotContain(boards!, b => b.Id == board.Id);
        Assert.Equal("To do: Secret", await board.LayoutAsync());
    }

    [Fact]
    public async Task A_member_can_change_the_board_but_not_manage_members_or_delete_it()
    {
        var alice = await fixture.AliceAsync();
        var board = await TestBoard.CreateAsync(alice);
        await board.AddMemberAsync("bob@example.test");
        var bob = await fixture.BobAsync();
        var asBob = new TestBoard(bob, board.Id);

        await asBob.AddCardAsync(await asBob.AddListAsync("To do"), "From Bob");
        var add = await bob.PostAsJsonAsync($"{board.Url}/members", new AddMemberRequest("carol@example.test"), TestContext.Current.CancellationToken);
        var members = (await asBob.ReadAsync()).Members;
        var remove = await bob.DeleteAsync($"{board.Url}/members/{members[0].UserId}", TestContext.Current.CancellationToken);
        var delete = await bob.DeleteAsync(board.Url, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, add.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, remove.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
        Assert.Equal("To do: From Bob", await board.LayoutAsync());
        Assert.Equal(2, members.Count);
    }

    [Fact]
    public async Task Ids_from_another_board_are_refused()
    {
        var alice = await fixture.AliceAsync();
        var mine = await TestBoard.CreateAsync(alice);
        var myList = await mine.AddListAsync("Mine");
        var myCard = await mine.AddCardAsync(myList, "Card");

        // Bob owns this one. Alice is not a member of it.
        var bob = await fixture.BobAsync();
        var theirs = await TestBoard.CreateAsync(bob);
        var theirList = await theirs.AddListAsync("Theirs");
        var theirCard = await theirs.AddCardAsync(theirList, "Private");
        var theirLabel = await theirs.AddLabelAsync("Theirs");
        var card = await mine.ReadCardAsync(myCard);
        var cancel = TestContext.Current.CancellationToken;

        Assert.Equal(HttpStatusCode.NotFound, (await alice.GetAsync($"{mine.Url}/cards/{theirCard}", cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.DeleteAsync($"{mine.Url}/cards/{theirCard}", cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await mine.UpdateCardAsync(theirCard, TestBoard.Unchanged(card))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await mine.MoveCardAsync(theirCard, myList)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await mine.MoveCardAsync(myCard, theirList)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.PostAsJsonAsync($"{mine.Url}/lists/{theirList}/cards", new CreateCardRequest("x"), cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.PutAsJsonAsync($"{mine.Url}/lists/{theirList}", new NameRequest("x"), cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.PutAsJsonAsync($"{mine.Url}/lists/{theirList}/position", new MoveListRequest(0), cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.PutAsJsonAsync($"{mine.Url}/labels/{theirLabel}", new NameRequest("x"), cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await mine.UpdateCardAsync(myCard, TestBoard.Unchanged(card) with { LabelIds = [theirLabel] })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await mine.UpdateCardAsync(myCard, TestBoard.Unchanged(card) with { MoveToListId = theirList })).StatusCode);

        Assert.Equal("Theirs: Private", await theirs.LayoutAsync());
        Assert.Equal("Mine: Card", await mine.LayoutAsync());
    }

    [Fact]
    public async Task Only_members_can_be_assigned_to_a_card()
    {
        var alice = await fixture.AliceAsync();
        var board = await TestBoard.CreateAsync(alice);
        var cardId = await board.AddCardAsync(await board.AddListAsync("To do"), "Card");
        var carolId = await fixture.QueryAsync(db => db.Users.Where(u => u.Email == "carol@example.test").Select(u => u.Id).SingleAsync());

        var response = await board.UpdateCardAsync(cardId, TestBoard.Unchanged(await board.ReadCardAsync(cardId)) with { AssigneeIds = [carolId] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await board.ReadCardAsync(cardId)).AssigneeIds);
    }
}

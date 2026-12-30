using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Data.Tests;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

/// <summary>Who gets in. These tests take the endpoints from the server, so a new one is covered too.</summary>
public partial class AccessTests(PostgresFixture postgres) : ServerTest(postgres)
{
    [Fact]
    public async Task Every_endpoint_but_sign_in_needs_a_signed_in_user()
    {
        var anonymous = App.CreateClient();
        var endpoints = ApiEndpoints().Where(e => e.Path != "/api/auth/login").ToList();
        Assert.True(endpoints.Count > 20);

        foreach (var (method, path) in endpoints)
        {
            var response = await anonymous.SendAsync(Request(method, path, _ => Guid.NewGuid()), Cancel);

            await AssertStatusAsync(HttpStatusCode.Unauthorized, response);
        }
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_finds_no_part_of_the_board()
    {
        var board = await BoardAsync();
        var card = board.Lists[0].Cards[0];
        var ids = new Dictionary<string, Guid>
        {
            ["boardId"] = BoardId,
            ["listId"] = board.Lists[0].Id,
            ["cardId"] = card.Id,
            ["labelId"] = board.Labels[0].Id,
            ["userId"] = board.Members[1].UserId,
        };
        var endpoints = ApiEndpoints().Where(e => e.Path.Contains("{boardId")).ToList();
        Assert.True(endpoints.Count > 15);

        foreach (var (method, path) in endpoints)
        {
            var response = await Carol.SendAsync(Request(method, path, name => ids[name]), Cancel);

            await AssertStatusAsync(HttpStatusCode.NotFound, response);
        }

        Assert.Equivalent(board, await BoardAsync(), strict: true);
        Assert.Empty(await GetAsync<List<BoardSummary>>(Carol, "/api/boards"));
    }

    [Fact]
    public async Task A_member_who_is_not_the_owner_cannot_manage_members_or_delete_the_board()
    {
        var bobId = await UserIdAsync("Bob Lind");

        HttpResponseMessage[] responses =
        [
            await Bob.PostAsJsonAsync(Url("members"), new AddMemberRequest("carol@example.test"), Cancel),
            await Bob.DeleteAsync(Url($"members/{bobId}"), Cancel),
            await Bob.DeleteAsync(Url(), Cancel),
        ];

        foreach (var response in responses)
        {
            await AssertStatusAsync(HttpStatusCode.Forbidden, response);
        }

        Assert.Equal(2, (await BoardAsync()).Members.Count);
    }

    [Fact]
    public async Task The_ids_of_one_board_do_not_work_on_another()
    {
        // Carol has a board of her own and tries what is on Alice's board through it.
        var own = await ReadAsync<BoardSummary>(
            await Carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Carol's"), Cancel));
        var board = await BoardAsync();
        var card = await CardAsync("Design the pricing page");
        var url = $"/api/boards/{own.Id}";

        HttpResponseMessage[] responses =
        [
            await Carol.GetAsync($"{url}/cards/{card.Id}", Cancel),
            await Carol.PutAsJsonAsync($"{url}/cards/{card.Id}", Unchanged(card), Cancel),
            await Carol.DeleteAsync($"{url}/cards/{card.Id}", Cancel),
            await Carol.PostAsync($"{url}/cards/{card.Id}/restore", null, Cancel),
            await Carol.PutAsJsonAsync(
                $"{url}/cards/{card.Id}/position", new MoveCardRequest(card.ListId, card.ListId, null), Cancel),
            await Carol.PostAsJsonAsync($"{url}/lists/{card.ListId}/cards", new CreateCardRequest("Mine"), Cancel),
            await Carol.PutAsJsonAsync($"{url}/lists/{card.ListId}", new RenameListRequest("Mine"), Cancel),
            await Carol.PutAsJsonAsync($"{url}/lists/{card.ListId}/position", new MoveListRequest(null), Cancel),
            await Carol.PutAsJsonAsync($"{url}/labels/{board.Labels[0].Id}", new RenameLabelRequest("Mine"), Cancel),
        ];

        foreach (var response in responses)
        {
            await AssertStatusAsync(HttpStatusCode.NotFound, response);
        }

        Assert.Equivalent(board, await BoardAsync(), strict: true);
    }

    [Fact]
    public async Task A_card_or_list_cannot_be_moved_next_to_something_of_another_board()
    {
        var other = await ReadAsync<BoardSummary>(
            await Alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Other"), Cancel));
        var elsewhere = await ReadAsync<ListDetails>(await Alice.PostAsJsonAsync(
            $"/api/boards/{other.Id}/lists", new CreateListRequest("Elsewhere"), Cancel));
        var board = await BoardAsync();
        var card = await CardAsync("Design the pricing page");

        HttpResponseMessage[] responses =
        [
            await Alice.PutAsJsonAsync(
                Url($"cards/{card.Id}/position"), new MoveCardRequest(card.ListId, elsewhere.Id, null), Cancel),
            await SaveAsync(Alice, card.Id, Unchanged(card) with { ListId = elsewhere.Id }),
            await Alice.PutAsJsonAsync(
                Url($"lists/{card.ListId}/position"), new MoveListRequest(elsewhere.Id), Cancel),
        ];

        foreach (var response in responses)
        {
            await AssertStatusAsync(HttpStatusCode.BadRequest, response);
        }

        Assert.Equivalent(board, await BoardAsync(), strict: true);
    }

    private List<(HttpMethod Method, string Path)> ApiEndpoints() =>
        App.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => (Path: e.RoutePattern.RawText!.TrimEnd('/'), e.Metadata.GetMetadata<IHttpMethodMetadata>()))
            .Where(e => e.Path.StartsWith("/api"))
            .SelectMany(e => (e.Item2?.HttpMethods ?? ["GET"]).Select(m => (new HttpMethod(m), e.Path)))
            .ToList();

    private static HttpRequestMessage Request(HttpMethod method, string path, Func<string, Guid> id)
    {
        var url = RouteParameter().Replace(path, match => id(match.Groups[1].Value).ToString());
        var request = new HttpRequestMessage(method, url);
        if (method == HttpMethod.Post || method == HttpMethod.Put)
        {
            // Holds what any endpoint asks for, so that a request fails for the reason under test only.
            request.Content = JsonContent.Create(new
            {
                name = "Name",
                title = "Title",
                email = "carol@example.test",
                password = "password",
                color = "Blue",
                version = 0,
                description = "",
                listId = Guid.NewGuid(),
                fromListId = Guid.NewGuid(),
                labelIds = Array.Empty<Guid>(),
                assigneeIds = Array.Empty<Guid>(),
                checklist = Array.Empty<object>(),
            });
        }

        return request;
    }

    [GeneratedRegex(@"\{\**(\w+)[^}]*\}")]
    private static partial Regex RouteParameter();
}

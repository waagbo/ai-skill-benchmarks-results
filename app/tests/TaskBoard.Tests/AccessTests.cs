using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;
using TaskBoard.TestSupport;

namespace TaskBoard.Tests;

public class AccessTests(Postgres postgres) : ApiTest(postgres)
{
    [Fact]
    public async Task Every_api_endpoint_but_sign_in_and_sign_out_refuses_someone_not_signed_in()
    {
        var client = Anonymous();
        var endpoints = App.Services.GetServices<EndpointDataSource>()
            .SelectMany(s => s.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api/") && e.Metadata.GetMetadata<HttpMethodMetadata>() is not null)
            .ToList();
        Assert.True(endpoints.Count > 10);

        foreach (var endpoint in endpoints)
        {
            var path = System.Text.RegularExpressions.Regex.Replace(
                endpoint.RoutePattern.RawText!, @"\{[^}]+\}", Guid.Empty.ToString());
            if (path is "/api/auth/login" or "/api/auth/logout")
            {
                continue;
            }

            var method = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods[0];
            using var request = new HttpRequestMessage(new HttpMethod(method), path + "?version=1")
            {
                Content = method is "POST" or "PUT" ? JsonContent.Create(new { }) : null,
            };
            var response = await client.SendAsync(request);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {path}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task Sign_in_gives_one_answer_for_a_wrong_password_and_an_unknown_user()
    {
        var client = Anonymous();
        var wrong = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", "nope"));
        var unknown = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("nobody@example.test", "nope"));

        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        var first = await wrong.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        var second = await unknown.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        Assert.Equal(first!.Detail, second!.Detail);
    }

    [Fact]
    public async Task Ten_wrong_passwords_lock_the_user_for_a_while()
    {
        var client = Anonymous();
        for (var i = 0; i < 10; i++)
        {
            await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", "nope"));
        }

        await AssertStatusAsync(HttpStatusCode.Unauthorized,
            client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", "Passw0rd!")));
    }

    [Fact]
    public async Task Sign_out_ends_the_session()
    {
        var alice = await SignInAsync("alice");
        await AssertStatusAsync(HttpStatusCode.NoContent, alice.PostAsJsonAsync("/api/auth/logout", new { }));
        await AssertStatusAsync(HttpStatusCode.Unauthorized, alice.GetAsync("/api/boards"));
    }

    [Fact]
    public async Task A_change_without_the_request_header_is_refused()
    {
        var alice = await SignInAsync("alice");
        alice.DefaultRequestHeaders.Remove(Api.RequestHeader);

        await AssertStatusAsync(HttpStatusCode.BadRequest,
            alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest("From another site")));
    }

    [Fact]
    public async Task Answers_carry_the_security_headers()
    {
        var response = await Anonymous().GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_can_neither_see_nor_change_the_board()
    {
        var alice = await SignInAsync("alice");
        var carol = await SignInAsync("carol");
        var board = await BoardAsync(alice);
        var url = $"/api/boards/{board.Id}";
        var list = List(board, "Backlog");
        var card = Card(board, "Write the redirect map");

        Assert.Empty((await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards"))!);
        Task<HttpResponseMessage>[] calls =
        [
            carol.GetAsync(url),
            carol.DeleteAsync(url),
            carol.PostAsJsonAsync($"{url}/lists", new ListNameRequest("x")),
            carol.PutAsJsonAsync($"{url}/lists/{list.Id}", new ListNameRequest("x")),
            carol.PostAsJsonAsync($"{url}/lists/{list.Id}/move", new MoveListRequest(1)),
            carol.PostAsJsonAsync($"{url}/lists/{list.Id}/cards", new CreateCardRequest("x")),
            carol.PutAsJsonAsync($"{url}/cards/{card.Id}", Unchanged(board, card)),
            carol.PostAsJsonAsync($"{url}/cards/{card.Id}/move", new MoveCardRequest(card.Version, list.Id, null)),
            carol.DeleteAsync($"{url}/cards/{card.Id}?version={card.Version}"),
            carol.PostAsJsonAsync($"{url}/labels", new LabelRequest("x", LabelColor.Blue)),
            carol.PutAsJsonAsync($"{url}/labels/{board.Labels[0].Id}", new LabelRequest("x", LabelColor.Blue)),
            carol.PostAsJsonAsync($"{url}/members", new AddMemberRequest("carol@example.test")),
            carol.DeleteAsync($"{url}/members/{board.Members[1].Id}"),
        ];
        foreach (var call in calls)
        {
            await AssertStatusAsync(HttpStatusCode.NotFound, call);
        }
    }

    [Fact]
    public async Task Ids_of_one_board_do_not_work_through_another()
    {
        var alice = await SignInAsync("alice");
        var carol = await SignInAsync("carol");
        var board = await BoardAsync(alice);
        var created = await (await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Carol's")))
            .Content.ReadFromJsonAsync<BoardSummaryDto>();
        var url = $"/api/boards/{created!.Id}";
        await carol.PostAsJsonAsync($"{url}/lists", new ListNameRequest("Mine"));
        var mine = (await carol.GetFromJsonAsync<BoardDto>(url))!.Lists[0];
        var card = Card(board, "Write the redirect map");

        await AssertStatusAsync(HttpStatusCode.NotFound,
            carol.PutAsJsonAsync($"{url}/cards/{card.Id}", Unchanged(board, card) with { ListId = mine.Id }));
        await AssertStatusAsync(HttpStatusCode.NotFound,
            carol.PostAsJsonAsync($"{url}/cards/{card.Id}/move", new MoveCardRequest(card.Version, mine.Id, null)));
        await AssertStatusAsync(HttpStatusCode.NotFound,
            carol.PostAsJsonAsync($"{url}/lists/{board.Lists[0].Id}/cards", new CreateCardRequest("x")));
        await AssertStatusAsync(HttpStatusCode.NotFound,
            carol.PutAsJsonAsync($"{url}/lists/{board.Lists[0].Id}", new ListNameRequest("x")));
    }

    [Fact]
    public async Task Only_the_owner_manages_members_and_deletes_the_board()
    {
        var alice = await SignInAsync("alice");
        var bob = await SignInAsync("bob");
        var board = await BoardAsync(alice);
        var url = $"/api/boards/{board.Id}";

        await AssertStatusAsync(HttpStatusCode.Forbidden, bob.PostAsJsonAsync($"{url}/members", new AddMemberRequest("carol@example.test")));
        await AssertStatusAsync(HttpStatusCode.Forbidden, bob.DeleteAsync($"{url}/members/{board.OwnerId}"));
        await AssertStatusAsync(HttpStatusCode.Forbidden, bob.DeleteAsync(url));

        await AssertStatusAsync(HttpStatusCode.NoContent, alice.DeleteAsync(url));
        await AssertStatusAsync(HttpStatusCode.NotFound, bob.GetAsync(url));
    }

    [Fact]
    public async Task The_owner_adds_an_existing_user_by_email_and_cannot_be_removed()
    {
        var alice = await SignInAsync("alice");
        var carol = await SignInAsync("carol");
        var board = await BoardAsync(alice);
        var url = $"/api/boards/{board.Id}";

        await AssertStatusAsync(HttpStatusCode.BadRequest, alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("nobody@example.test")));
        await AssertStatusAsync(HttpStatusCode.BadRequest, alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("bob@example.test")));
        await AssertStatusAsync(HttpStatusCode.BadRequest, alice.DeleteAsync($"{url}/members/{board.OwnerId}"));
        await AssertStatusAsync(HttpStatusCode.NoContent, alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest("Carol@Example.test")));

        await AssertStatusAsync(HttpStatusCode.OK, carol.GetAsync(url));
    }

    [Fact]
    public async Task A_removed_member_loses_access_and_assignments()
    {
        var alice = await SignInAsync("alice");
        var bob = await SignInAsync("bob");
        var board = await BoardAsync(alice);
        var url = $"/api/boards/{board.Id}";
        var bobId = board.Members.Single(m => m.Name == "Bob Lind").Id;
        var before = Card(board, "Accessibility audit");

        await AssertStatusAsync(HttpStatusCode.NoContent, alice.DeleteAsync($"{url}/members/{bobId}"));

        await AssertStatusAsync(HttpStatusCode.NotFound, bob.GetAsync(url));
        var after = await BoardAsync(alice);
        Assert.DoesNotContain(after.Lists.SelectMany(l => l.Cards), c => c.AssigneeIds.Contains(bobId));
        // A dialog opened before the removal must not put Bob back.
        await AssertStatusAsync(HttpStatusCode.Conflict,
            alice.PutAsJsonAsync($"{url}/cards/{before.Id}", Unchanged(board, before)));
    }
}

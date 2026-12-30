using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Tests;

public sealed class AccessTests(Database database)
{
    private App App => database.App;

    [Fact]
    public async Task Every_api_endpoint_but_signing_in_and_out_refuses_anonymous_callers()
    {
        using var client = App.CreateApiClient();
        var endpoints = App.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => (
                Path: "/" + e.RoutePattern.RawText!.TrimStart('/'),
                Method: e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.FirstOrDefault() ?? "GET"))
            .Where(e => e.Path.StartsWith("/api/") && e.Path is not ("/api/auth/login" or "/api/auth/logout"))
            .ToList();

        Assert.True(endpoints.Count >= 15, $"only {endpoints.Count} endpoints found");

        foreach (var (path, method) in endpoints)
        {
            var url = System.Text.RegularExpressions.Regex.Replace(path, @"\{[^}]*\}", Guid.NewGuid().ToString());
            using var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(new { }) };
            var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {path} answered {(int)response.StatusCode}");
        }
    }

    [Fact]
    public async Task Changes_without_the_request_header_are_refused()
    {
        using var alice = await App.SignInAsync("alice");
        alice.DefaultRequestHeaders.Remove(ApiHeaders.CsrfHeader);

        var response = await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Forged"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_wrong_password_does_not_sign_in()
    {
        using var client = App.CreateApiClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", "wrong"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/boards", TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task Simultaneous_sign_ins_work_after_a_failed_attempt()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = await CreateUserAsync();
        using var client = App.CreateApiClient();
        await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "wrong"), ct);

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            using var other = App.CreateApiClient();
            return (await other.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Passw0rd!"), ct)).StatusCode;
        }));

        Assert.All(responses, status => Assert.Equal(HttpStatusCode.OK, status));
    }

    [Fact]
    public async Task Repeated_wrong_passwords_lock_the_account_even_when_sent_at_once()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = await CreateUserAsync();

        await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            using var attacker = App.CreateApiClient();
            await attacker.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "guess"), ct);
        }));

        using var client = App.CreateApiClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Passw0rd!"), ct);
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    /// <summary>A user of its own, so that lockout cannot disturb other tests.</summary>
    private async Task<string> CreateUserAsync()
    {
        await using var scope = App.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var email = $"{Guid.NewGuid():N}@example.test";
        var result = await users.CreateAsync(new AppUser { UserName = email, Email = email, DisplayName = "Temp" }, "Passw0rd!");
        Assert.True(result.Succeeded);
        return email;
    }

    [Fact]
    public async Task A_non_member_can_neither_see_nor_change_a_board()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await App.SignInAsync("alice");
        var boardId = await alice.CreateBoardAsync("Private");
        var listId = await alice.CreateListAsync(boardId, "List");
        var cardId = await alice.CreateCardAsync(listId, "Secret");
        var card = await alice.GetCardAsync(cardId);
        using var carol = await App.SignInAsync("carol");

        HttpResponseMessage[] attempts =
        [
            await carol.GetAsync($"/api/boards/{boardId}", ct),
            await carol.GetAsync($"/api/cards/{cardId}", ct),
            await carol.PostAsJsonAsync($"/api/boards/{boardId}/lists", new CreateListRequest("x"), ct),
            await carol.PutAsJsonAsync($"/api/lists/{listId}", new RenameListRequest("x"), ct),
            await carol.PostAsJsonAsync($"/api/lists/{listId}/move", new MoveListRequest(0), ct),
            await carol.PostAsJsonAsync($"/api/lists/{listId}/cards", new CreateCardRequest("x"), ct),
            await carol.PutAsJsonAsync($"/api/cards/{cardId}", card.ToUpdate(), ct),
            await carol.PostAsJsonAsync($"/api/cards/{cardId}/move", new MoveCardRequest(listId, null), ct),
            await carol.DeleteAsync($"/api/cards/{cardId}", ct),
            await carol.PostAsJsonAsync($"/api/boards/{boardId}/labels", new CreateLabelRequest("x", LabelColor.Red), ct),
            await carol.PostAsJsonAsync($"/api/boards/{boardId}/members", new AddMemberRequest("carol@example.test"), ct),
        ];

        Assert.All(attempts, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.DoesNotContain(await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", ct) ?? [], b => b.Id == boardId);
        Assert.Equal("Secret", await alice.LayoutAsync(boardId));
    }

    [Fact]
    public async Task A_card_cannot_be_moved_to_a_list_of_another_board()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await App.SignInAsync("alice");
        var own = await alice.CreateBoardAsync("Own");
        var cardId = await alice.CreateCardAsync(await alice.CreateListAsync(own, "List"), "Card");
        using var carol = await App.SignInAsync("carol");
        var foreignList = await carol.CreateListAsync(await carol.CreateBoardAsync("Carol's"), "Theirs");

        var move = await alice.PostAsJsonAsync($"/api/cards/{cardId}/move", new MoveCardRequest(foreignList, null), ct);
        var update = await alice.PutAsJsonAsync($"/api/cards/{cardId}", (await alice.GetCardAsync(cardId)).ToUpdate() with { ListId = foreignList }, ct);

        Assert.Equal(HttpStatusCode.BadRequest, move.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
    }

    [Fact]
    public async Task Only_the_owner_manages_members_and_removal_takes_away_access_and_assignments()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await App.SignInAsync("alice");
        using var bob = await App.SignInAsync("bob");
        var boardId = await alice.CreateBoardAsync("Team");
        var cardId = await alice.CreateCardAsync(await alice.CreateListAsync(boardId, "List"), "Card");
        (await alice.PostAsJsonAsync($"/api/boards/{boardId}/members", new AddMemberRequest("bob@example.test"), ct)).EnsureSuccessStatusCode();

        var members = (await bob.GetBoardAsync(boardId)).Members;
        var bobId = members.Single(m => !m.IsOwner).UserId;
        var aliceId = members.Single(m => m.IsOwner).UserId;
        (await bob.PutAsJsonAsync($"/api/cards/{cardId}", (await bob.GetCardAsync(cardId)).ToUpdate() with { AssigneeIds = [bobId] }, ct))
            .EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Forbidden,
            (await bob.PostAsJsonAsync($"/api/boards/{boardId}/members", new AddMemberRequest("carol@example.test"), ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.DeleteAsync($"/api/boards/{boardId}/members/{aliceId}", ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.DeleteAsync($"/api/boards/{boardId}/members/{aliceId}", ct)).StatusCode);

        (await alice.DeleteAsync($"/api/boards/{boardId}/members/{bobId}", ct)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{boardId}", ct)).StatusCode);
        Assert.Empty((await alice.GetCardAsync(cardId)).AssigneeIds);
    }
}

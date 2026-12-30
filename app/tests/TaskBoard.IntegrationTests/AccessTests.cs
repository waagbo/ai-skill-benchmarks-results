using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public partial class AccessTests(PostgresFixture postgres) : ApiTest(postgres)
{
    /// <summary>Every method and path under /api, as the running application has them.</summary>
    private List<(HttpMethod Method, string Pattern)> Routes() =>
        App.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api", StringComparison.Ordinal))
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods
                .Select(method => (new HttpMethod(method), e.RoutePattern.RawText!)) ?? [])
            .ToList();

    [GeneratedRegex(@"\{(\w+)(:\w+)?\}")]
    private static partial Regex Parameter();

    /// <summary>A request with real ids and a body that binds on every route, so only access can refuse it.</summary>
    private Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string pattern)
    {
        var card = CardNamed("Design the pricing page");
        var ids = new Dictionary<string, Guid>
        {
            ["boardId"] = Seeded.Id,
            ["listId"] = List("Backlog").Id,
            ["cardId"] = card.Id,
            ["userId"] = Seeded.Members.Single(m => m.Email == App.Bob).UserId,
        };
        var request = new HttpRequestMessage(method, Parameter().Replace(pattern, m => ids[m.Groups[1].Value].ToString()));
        if (method != HttpMethod.Get && method != HttpMethod.Delete)
        {
            request.Content = JsonContent.Create(new
            {
                Name = "Intruder", Title = "Intruder", Description = "", DueDate = (DateOnly?)null,
                ListId = List("Done").Id, BeforeCardId = (Guid?)null, Index = 0, Color = 0, Email = App.Carol,
                Password = "wrong", LabelIds = Array.Empty<Guid>(), AssigneeIds = Array.Empty<Guid>(),
                Checklist = Array.Empty<object>(), Version = 0,
            });
        }

        return client.SendAsync(request, Cancel);
    }

    [Fact]
    public async Task Without_signing_in_only_the_sign_in_route_answers()
    {
        var anonymous = App.Anonymous();
        var routes = Routes().Where(r => r.Pattern != "/api/auth/login").ToList();
        Assert.True(routes.Count >= 16, $"Found only {routes.Count} routes.");

        foreach (var (method, pattern) in routes)
        {
            using var response = await Send(anonymous, method, pattern);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized,
                $"{method} {pattern} answered {response.StatusCode}");
        }
    }

    [Fact]
    public async Task A_signed_in_outsider_finds_nothing_on_any_board_route()
    {
        var carol = await App.SignedInAs(App.Carol);
        var routes = Routes().Where(r => r.Pattern.Contains("{boardId")).ToList();
        Assert.True(routes.Count >= 12, $"Found only {routes.Count} board routes.");
        var before = await Reload();

        foreach (var (method, pattern) in routes)
        {
            using var response = await Send(carol, method, pattern);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound,
                $"{method} {pattern} answered {response.StatusCode}");
        }

        Assert.Empty((await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", Cancel))!);
        Assert.Equivalent(before, await Reload(), strict: true);
    }

    [Fact]
    public async Task Ids_from_another_board_are_refused_on_your_own_board()
    {
        var carol = await App.SignedInAs(App.Carol);
        var created = await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Carol's"), Cancel);
        var own = (await created.Content.ReadFromJsonAsync<BoardSummaryDto>(Cancel))!;
        var url = $"/api/boards/{own.Id}";
        await Expect(HttpStatusCode.NoContent, carol.PostAsJsonAsync($"{url}/lists", new CreateListRequest("Mine"), Cancel));
        var myList = (await carol.GetFromJsonAsync<BoardDto>(url, Cancel))!.Lists.Single();
        await Expect(HttpStatusCode.NoContent,
            carol.PostAsJsonAsync($"{url}/lists/{myList.Id}/cards", new CreateCardRequest("My card"), Cancel));
        var myCard = (await carol.GetFromJsonAsync<BoardDto>(url, Cancel))!.Lists.Single().Cards.Single();

        var theirCard = CardNamed("Design the pricing page").Id;
        var theirList = List("Backlog").Id;
        var save = new UpdateCardRequest("x", "", null, null, [], [], [], 0);

        await Expect(HttpStatusCode.NotFound, carol.GetAsync($"{url}/cards/{theirCard}", Cancel));
        await Expect(HttpStatusCode.NotFound, carol.PutAsJsonAsync($"{url}/cards/{theirCard}", save, Cancel));
        await Expect(HttpStatusCode.NotFound, carol.DeleteAsync($"{url}/cards/{theirCard}", Cancel));
        await Expect(HttpStatusCode.NotFound,
            carol.PutAsJsonAsync($"{url}/lists/{theirList}", new RenameListRequest("x"), Cancel));
        await Expect(HttpStatusCode.NotFound,
            carol.PutAsJsonAsync($"{url}/lists/{theirList}/position", new MoveListRequest(0), Cancel));
        await Expect(HttpStatusCode.NotFound,
            carol.PostAsJsonAsync($"{url}/lists/{theirList}/cards", new CreateCardRequest("x"), Cancel));
        await Expect(HttpStatusCode.NotFound,
            carol.PutAsJsonAsync($"{url}/cards/{myCard.Id}/position", new MoveCardRequest(theirList, null), Cancel));
        await Expect(HttpStatusCode.BadRequest,
            carol.PutAsJsonAsync($"{url}/cards/{myCard.Id}", save with { ListId = theirList }, Cancel));
        await Expect(HttpStatusCode.BadRequest,
            carol.PutAsJsonAsync($"{url}/cards/{myCard.Id}", save with { LabelIds = [Seeded.Labels[0].Id] }, Cancel));
        await Expect(HttpStatusCode.BadRequest, carol.PutAsJsonAsync($"{url}/cards/{myCard.Id}",
            save with { AssigneeIds = [Seeded.Members[0].UserId] }, Cancel));
    }

    [Fact]
    public async Task A_change_without_the_client_header_is_refused()
    {
        Alice.DefaultRequestHeaders.Remove(ApiHeaders.CsrfName);

        await Expect(HttpStatusCode.BadRequest,
            Alice.PostAsJsonAsync($"{BoardUrl}/lists", new CreateListRequest("Forged"), Cancel));
        await Expect(HttpStatusCode.BadRequest,
            App.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(App.Alice, "Passw0rd!"), Cancel));
        Assert.Equal(4, (await Reload()).Lists.Count);
    }

    [Fact]
    public async Task The_sign_in_cookie_is_closed_to_scripts_and_other_sites()
    {
        var response = await App.Anonymous().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(App.Alice, DevelopmentSeed.Password), Cancel);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.DoesNotContain("expires=", cookie);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        await Expect(HttpStatusCode.OK, Alice.GetAsync("/api/auth/me", Cancel));
        await Expect(HttpStatusCode.NoContent, Alice.PostAsync("/api/auth/logout", null, Cancel));
        await Expect(HttpStatusCode.Unauthorized, Alice.GetAsync("/api/auth/me", Cancel));
    }

    [Theory]
    [InlineData(App.Alice, "wrong")]
    [InlineData("nobody@example.test", "Passw0rd!")]
    public async Task A_wrong_email_or_password_gets_the_same_refusal(string email, string password)
    {
        var response = await App.Anonymous().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Cancel);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Sign-in failed", await response.Content.ReadAsStringAsync(Cancel));
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Ten_wrong_passwords_lock_the_account_even_for_the_right_one()
    {
        var client = App.Anonymous();
        for (var i = 0; i < 10; i++)
        {
            await Expect(HttpStatusCode.Unauthorized,
                client.PostAsJsonAsync("/api/auth/login", new LoginRequest(App.Carol, "wrong"), Cancel));
        }

        await Expect(HttpStatusCode.Unauthorized,
            client.PostAsJsonAsync("/api/auth/login", new LoginRequest(App.Carol, DevelopmentSeed.Password), Cancel));

        using var scope = App.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        Assert.True(await users.IsLockedOutAsync((await users.FindByEmailAsync(App.Carol))!));
    }

    [Fact]
    public async Task Passwords_are_stored_hashed()
    {
        using var scope = App.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var alice = (await users.FindByEmailAsync(App.Alice))!;

        Assert.DoesNotContain(DevelopmentSeed.Password, alice.PasswordHash);
    }

    [Fact]
    public async Task Only_the_owner_changes_members()
    {
        var bobId = Seeded.Members.Single(m => m.Email == App.Bob).UserId;

        await Expect(HttpStatusCode.Forbidden,
            Bob.PostAsJsonAsync($"{BoardUrl}/members", new AddMemberRequest(App.Carol), Cancel));
        await Expect(HttpStatusCode.Forbidden, Bob.DeleteAsync($"{BoardUrl}/members/{bobId}", Cancel));
        Assert.Equal(2, (await Reload()).Members.Count);
    }

    [Fact]
    public async Task An_added_member_gets_in_and_a_removed_one_is_out_and_unassigned()
    {
        var carol = await App.SignedInAs(App.Carol);
        await Expect(HttpStatusCode.NoContent,
            Alice.PostAsJsonAsync($"{BoardUrl}/members", new AddMemberRequest(" CAROL@example.test "), Cancel));
        await Expect(HttpStatusCode.OK, carol.GetAsync(BoardUrl, Cancel));
        await Expect(HttpStatusCode.Conflict,
            Alice.PostAsJsonAsync($"{BoardUrl}/members", new AddMemberRequest(App.Carol), Cancel));
        await Expect(HttpStatusCode.NotFound,
            Alice.PostAsJsonAsync($"{BoardUrl}/members", new AddMemberRequest("nobody@example.test"), Cancel));

        var bobId = Seeded.Members.Single(m => m.Email == App.Bob).UserId;
        await Expect(HttpStatusCode.NoContent, Alice.DeleteAsync($"{BoardUrl}/members/{bobId}", Cancel));

        await Expect(HttpStatusCode.NotFound, Bob.GetAsync(BoardUrl, Cancel));
        var board = await Reload();
        Assert.DoesNotContain(board.Lists.SelectMany(l => l.Cards), c => c.AssigneeIds.Contains(bobId));
        Assert.Contains(board.Lists.SelectMany(l => l.Cards), c => c.AssigneeIds.Count > 0);
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        var aliceId = Seeded.Members.Single(m => m.Email == App.Alice).UserId;

        await Expect(HttpStatusCode.BadRequest, Alice.DeleteAsync($"{BoardUrl}/members/{aliceId}", Cancel));
    }
}

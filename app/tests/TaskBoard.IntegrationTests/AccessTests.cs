using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

[Collection("app")]
public class AccessTests(AppFixture app)
{
    [Theory]
    [InlineData("GET", "api/auth/me")]
    [InlineData("GET", "api/boards")]
    [InlineData("POST", "api/boards")]
    [InlineData("GET", "api/boards/6f1c5a50-0000-0000-0000-000000000000")]
    [InlineData("DELETE", "api/boards/6f1c5a50-0000-0000-0000-000000000000")]
    public async Task Without_signing_in_the_api_answers_401(string method, string url) =>
        await app.Anonymous().SendAsync(new HttpRequestMessage(new(method), url)
        { Content = JsonContent.Create(new NameRequest("x")) }).Expect(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task A_wrong_password_or_unknown_email_is_refused_alike()
    {
        var client = app.Anonymous();
        await client.PostAsJsonAsync("api/auth/login", new LoginRequest("alice@example.test", "nope"))
            .Expect(HttpStatusCode.Unauthorized);
        await client.PostAsJsonAsync("api/auth/login", new LoginRequest("nobody@example.test", "Passw0rd!"))
            .Expect(HttpStatusCode.Unauthorized);
        await client.GetAsync("api/auth/me").Expect(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_session_cookie_is_http_only_and_same_site_and_ends_at_sign_out()
    {
        var client = app.Anonymous();
        var login = await client.PostAsJsonAsync("api/auth/login",
            new LoginRequest("alice@example.test", "Passw0rd!"));
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Equal("Alice Berg", (await client.Get<UserDto>("api/auth/me")).Name);

        await client.PostAsync("api/auth/logout", null).Expect(HttpStatusCode.NoContent);
        await client.GetAsync("api/auth/me").Expect(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_change_without_the_anti_forgery_header_is_refused()
    {
        var client = await app.SignIn("alice");
        client.DefaultRequestHeaders.Remove(Api.AntiForgeryHeader);
        await client.PostAsJsonAsync("api/boards", new NameRequest("Forged")).Expect(HttpStatusCode.BadRequest);
        Assert.DoesNotContain(await client.Get<List<BoardSummaryDto>>("api/boards"), b => b.Name == "Forged");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("api/auth/me")]
    public async Task Every_answer_carries_the_security_headers(string url)
    {
        var response = await app.Anonymous().GetAsync(url);
        string Header(string name) => string.Join(",", response.Headers.GetValues(name));
        Assert.Contains("default-src 'self'", Header("Content-Security-Policy"));
        Assert.Contains("frame-ancestors 'none'", Header("Content-Security-Policy"));
        Assert.Equal("nosniff", Header("X-Content-Type-Options"));
        Assert.Equal("no-referrer", Header("Referrer-Policy"));
    }

    [Fact]
    public async Task Users_see_only_their_own_boards()
    {
        var carol = await app.SignIn("carol");
        Assert.DoesNotContain(await carol.Get<List<BoardSummaryDto>>("api/boards"), b => b.Name == "Website relaunch");
        var bob = await app.SignIn("bob");
        var relaunch = Assert.Single(await bob.Get<List<BoardSummaryDto>>("api/boards"), b => b.Name == "Website relaunch");
        Assert.Equal(BoardRole.Member, relaunch.MyRole);
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_learns_nothing_and_changes_nothing()
    {
        var alice = await app.SignIn("alice");
        var id = await alice.NewBoard();
        var carol = await app.SignIn("carol");

        await carol.GetAsync($"api/boards/{id}").Expect(HttpStatusCode.NotFound);
        await carol.DeleteAsync($"api/boards/{id}").Expect(HttpStatusCode.NotFound);
        await carol.PostAsJsonAsync($"api/boards/{id}/members", new AddMemberRequest("carol@example.test"))
            .Expect(HttpStatusCode.NotFound);
        Assert.Single((await alice.Board(id)).Members);
    }

    [Fact]
    public async Task The_owner_adds_and_removes_members_by_email()
    {
        var alice = await app.SignIn("alice");
        var id = await alice.NewBoard();
        var carol = await app.SignIn("carol");

        var carolId = await alice.Create($"api/boards/{id}/members", new AddMemberRequest(" Carol@Example.test "));
        Assert.Equal(BoardRole.Member, (await carol.Board(id)).MyRole);

        await alice.DeleteAsync($"api/boards/{id}/members/{carolId}").Expect(HttpStatusCode.NoContent);
        await carol.GetAsync($"api/boards/{id}").Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Adding_an_unknown_email_or_an_existing_member_says_why()
    {
        var alice = await app.SignIn("alice");
        var id = await alice.NewBoard();
        await alice.PostAsJsonAsync($"api/boards/{id}/members", new AddMemberRequest("nobody@example.test"))
            .Expect(HttpStatusCode.BadRequest);
        await alice.PostAsJsonAsync($"api/boards/{id}/members", new AddMemberRequest("alice@example.test"))
            .Expect(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_member_cannot_manage_members_or_delete_the_board()
    {
        var alice = await app.SignIn("alice");
        var id = await alice.NewBoard();
        await alice.Create($"api/boards/{id}/members", new AddMemberRequest("bob@example.test"));
        var bob = await app.SignIn("bob");
        var aliceId = (await alice.Get<UserDto>("api/auth/me")).Id;

        await bob.PostAsJsonAsync($"api/boards/{id}/members", new AddMemberRequest("carol@example.test"))
            .Expect(HttpStatusCode.Forbidden);
        await bob.DeleteAsync($"api/boards/{id}/members/{aliceId}").Expect(HttpStatusCode.Forbidden);
        await bob.DeleteAsync($"api/boards/{id}").Expect(HttpStatusCode.Forbidden);
        Assert.Equal(2, (await alice.Board(id)).Members.Count);
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        var alice = await app.SignIn("alice");
        var id = await alice.NewBoard();
        var aliceId = (await alice.Get<UserDto>("api/auth/me")).Id;
        await alice.DeleteAsync($"api/boards/{id}/members/{aliceId}").Expect(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_deleted_board_is_gone_for_everyone()
    {
        var alice = await app.SignIn("alice");
        var id = await alice.NewBoard();
        await alice.DeleteAsync($"api/boards/{id}").Expect(HttpStatusCode.NoContent);
        await alice.GetAsync($"api/boards/{id}").Expect(HttpStatusCode.NotFound);
        Assert.DoesNotContain(await alice.Get<List<BoardSummaryDto>>("api/boards"), b => b.Id == id);
    }

    [Fact]
    public async Task A_body_that_cannot_be_read_is_the_callers_error()
    {
        var alice = await app.SignIn("alice");
        await alice.PostAsync("api/boards", new StringContent("{not json", System.Text.Encoding.UTF8, "application/json"))
            .Expect(HttpStatusCode.BadRequest);
    }
}

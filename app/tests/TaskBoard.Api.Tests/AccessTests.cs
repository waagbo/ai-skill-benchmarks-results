using System.Net;
using TaskBoard.Shared.Api;

namespace TaskBoard.Api.Tests;

public class AccessTests(TaskBoardApp app)
{
    public static TheoryData<string, string> ApiCalls => new()
    {
        { "GET", ApiRoutes.Session },
        { "GET", ApiRoutes.Boards },
        { "GET", ApiRoutes.Board(Guid.Empty) },
        { "GET", "/api/no-such-thing" },
        { "GET", "/api" },
        { "GET", "/API/Boards" },
        { "POST", ApiRoutes.SignOut },
        { "POST", ApiRoutes.Boards },
        { "DELETE", ApiRoutes.Board(Guid.Empty) },
        { "PUT", ApiRoutes.SignIn },
        { "POST", ApiRoutes.Lists(Guid.Empty) },
        { "PUT", ApiRoutes.List(Guid.Empty, Guid.Empty) },
        { "DELETE", ApiRoutes.List(Guid.Empty, Guid.Empty) },
        { "POST", ApiRoutes.ListMove(Guid.Empty, Guid.Empty) },
        { "POST", ApiRoutes.Cards(Guid.Empty, Guid.Empty) },
        { "GET", ApiRoutes.Card(Guid.Empty, Guid.Empty) },
        { "PUT", ApiRoutes.Card(Guid.Empty, Guid.Empty) },
        { "DELETE", ApiRoutes.Card(Guid.Empty, Guid.Empty) },
        { "POST", ApiRoutes.CardMove(Guid.Empty, Guid.Empty) },
        { "POST", ApiRoutes.Labels(Guid.Empty) },
        { "PUT", ApiRoutes.Label(Guid.Empty, Guid.Empty) },
        { "GET", ApiRoutes.Members(Guid.Empty) },
        { "POST", ApiRoutes.Members(Guid.Empty) },
        { "DELETE", ApiRoutes.Member(Guid.Empty, Guid.Empty) },
    };

    [Theory]
    [MemberData(nameof(ApiCalls))]
    public async Task Without_sign_in_the_api_answers_401(string method, string route)
    {
        using var browser = app.NewBrowser();

        var withToken = await browser.SendAsync(new HttpMethod(method), route, token: await browser.TokenAsync());
        var withoutToken = await browser.SendAsync(new HttpMethod(method), route);

        Assert.Equal(HttpStatusCode.Unauthorized, withToken.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
    }

    [Theory]
    [InlineData("/", "text/html")]
    [InlineData("/boards/anything", "text/html")]
    [InlineData("/_framework/blazor.webassembly.js", "text/javascript")]
    [InlineData("/app.css", "text/css")]
    public async Task The_client_loads_without_sign_in(string path, string type)
    {
        using var browser = app.NewBrowser();

        var answer = await browser.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal(type, answer.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task After_sign_out_the_api_answers_401_also_to_a_copy_of_the_cookie()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("alice@example.test");
        var copy = browser.Cookies.GetAllCookies().Single(cookie => cookie.Name == "taskboard.session");
        using var thief = app.NewBrowser();
        thief.Cookies.Add(new Cookie(copy.Name, copy.Value, copy.Path, copy.Domain));
        Assert.Equal(HttpStatusCode.OK, (await thief.GetAsync(ApiRoutes.Boards)).StatusCode);

        var signOut = await browser.PostAsync(ApiRoutes.SignOut);

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(ApiRoutes.Boards)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await thief.GetAsync(ApiRoutes.Boards)).StatusCode);
    }

    [Fact]
    public async Task Signing_in_over_a_session_gives_a_copy_of_the_old_cookie_nothing_new()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("alice@example.test");
        var copy = browser.Cookies.GetAllCookies().Single(cookie => cookie.Name == "taskboard.session");
        using var thief = app.NewBrowser();
        thief.Cookies.Add(new Cookie(copy.Name, copy.Value, copy.Path, copy.Domain));

        await browser.SignInAsync("carol@example.test");

        Assert.Equal("Carol Dahl", (await browser.ReadAsync<SessionInfo>(ApiRoutes.Session)).Name);
        // The copy may still be alice's, never carol's.
        var seen = await thief.GetAsync(ApiRoutes.Session);
        Assert.DoesNotContain("Carol", await seen.Content.ReadAsStringAsync(Browser.Cancel));
    }

    [Fact]
    public async Task Signing_out_leaves_the_same_user_signed_in_elsewhere()
    {
        using var laptop = app.NewBrowser();
        using var phone = app.NewBrowser();
        await laptop.SignInAsync("alice@example.test");
        await phone.SignInAsync("alice@example.test");

        await laptop.PostAsync(ApiRoutes.SignOut);

        Assert.Equal(HttpStatusCode.OK, (await phone.GetAsync(ApiRoutes.Boards)).StatusCode);
    }

    [Fact]
    public async Task A_change_without_a_valid_anti_forgery_token_is_refused_and_changes_nothing()
    {
        using var browser = app.NewBrowser();
        var request = new SignInRequest("alice@example.test", Browser.SeedPassword);
        var tokenBeforeSignIn = await browser.TokenAsync();

        var signInWithout = await browser.SendAsync(HttpMethod.Post, ApiRoutes.SignIn, request);
        var signInForged = await browser.SendAsync(HttpMethod.Post, ApiRoutes.SignIn, request, token: "forged");

        Assert.Equal(HttpStatusCode.BadRequest, signInWithout.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, signInForged.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(ApiRoutes.Session)).StatusCode);

        await browser.SignInAsync("alice@example.test");

        var signOutWithout = await browser.SendAsync(HttpMethod.Post, ApiRoutes.SignOut);
        var signOutOldToken = await browser.SendAsync(HttpMethod.Post, ApiRoutes.SignOut, token: tokenBeforeSignIn);

        Assert.Equal(HttpStatusCode.BadRequest, signOutWithout.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, signOutOldToken.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(ApiRoutes.Session)).StatusCode);
    }

    [Fact]
    public async Task The_session_cookie_is_out_of_reach_of_scripts_and_other_sites_and_lasts_14_days()
    {
        using var browser = app.NewBrowser();

        var answer = await browser.TrySignInAsync("alice@example.test", Browser.SeedPassword);

        var cookie = Assert.Single(
            answer.Headers.GetValues("Set-Cookie"), value => value.StartsWith("taskboard.session=")).ToLowerInvariant();
        Assert.Contains("; httponly", cookie);
        Assert.Contains("; samesite=strict", cookie);
        Assert.DoesNotContain("; secure", cookie); // Development serves plain HTTP.

        // With an end date, the cookie survives a restart of the browser.
        var expires = browser.Cookies.GetAllCookies().Single(c => c.Name == "taskboard.session").Expires;
        Assert.InRange(expires.ToUniversalTime() - DateTime.UtcNow, TimeSpan.FromDays(13.9), TimeSpan.FromDays(14.1));
    }
}

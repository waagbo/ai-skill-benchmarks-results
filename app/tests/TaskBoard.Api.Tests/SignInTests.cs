using System.Net.Http.Json;
using System.Net;
using TaskBoard.Shared.Api;

namespace TaskBoard.Api.Tests;

public class SignInTests(TaskBoardApp app)
{
    [Fact]
    public async Task A_wrong_password_and_an_unknown_address_get_the_same_answer()
    {
        using var browser = app.NewBrowser();

        var wrongPassword = await browser.TrySignInAsync("alice@example.test", "not-the-password");
        var unknownAddress = await browser.TrySignInAsync("nobody@example.test", Browser.SeedPassword);

        Assert.Equal(HttpStatusCode.BadRequest, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknownAddress.StatusCode);
        Assert.Equal(await ProblemAsync(wrongPassword), await ProblemAsync(unknownAddress));
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(ApiRoutes.Session)).StatusCode);
    }

    [Fact]
    public async Task Five_failures_lock_the_user_out_for_five_minutes()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("carol@example.test"); // Starts the count at zero.

        await FailAsync(browser, "carol@example.test", times: 4);
        await browser.SignInAsync("carol@example.test"); // Four do not lock, and success forgets them.

        await FailAsync(browser, "carol@example.test", times: 5);
        var seconds = await app.SqlAsync(
            """
            select extract(epoch from "LockoutEnd" - now())::float8 from "AspNetUsers"
            where "Email" = 'carol@example.test'
            """);
        Assert.InRange((double)seconds!, 285, 301);

        // As if the 5 minutes were nearly over.
        await EndLockoutAsync("carol@example.test", "5 seconds");
        var locked = await browser.TrySignInAsync("carol@example.test", Browser.SeedPassword);
        Assert.Equal(HttpStatusCode.BadRequest, locked.StatusCode);
        var unknownAddress = await browser.TrySignInAsync("nobody@example.test", Browser.SeedPassword);
        Assert.Equal(await ProblemAsync(unknownAddress), await ProblemAsync(locked));

        // As if they were over.
        await EndLockoutAsync("carol@example.test", "-1 second");
        await browser.SignInAsync("carol@example.test");
    }

    [Fact]
    public async Task Guesses_sent_at_the_same_time_do_not_get_round_the_lockout()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("bob@example.test"); // Starts the count at zero.
        var token = await browser.TokenAsync();

        using var guesser = app.NewBrowser();
        var guesserToken = await guesser.TokenAsync();
        var guesses = await Task.WhenAll(Enumerable.Range(0, 30).Select(i => guesser.SendAsync(
            HttpMethod.Post, ApiRoutes.SignIn, new SignInRequest("bob@example.test", $"guess-{i}"), guesserToken)));

        Assert.All(guesses, guess => Assert.Equal(HttpStatusCode.BadRequest, guess.StatusCode));
        var rightPassword = await guesser.TrySignInAsync("bob@example.test", Browser.SeedPassword);
        Assert.Equal(HttpStatusCode.BadRequest, rightPassword.StatusCode);

        // Leave bob usable for the other tests.
        await EndLockoutAsync("bob@example.test", "-1 second");
    }

    private Task<object?> EndLockoutAsync(string email, string fromNow) => app.SqlAsync(
        $"""update "AspNetUsers" set "LockoutEnd" = now() + interval '{fromNow}' where "Email" = '{email}'""");

    private static async Task FailAsync(Browser browser, string email, int times)
    {
        for (var i = 0; i < times; i++)
        {
            var answer = await browser.TrySignInAsync(email, "not-the-password");
            Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        }
    }

    /// <summary>What the answer says, without the id that differs in every answer.</summary>
    private static async Task<string> ProblemAsync(HttpResponseMessage answer)
    {
        var problem = await answer.Content.ReadFromJsonAsync<ProblemDetails>(Browser.Cancel);
        return $"{problem!.Status} {problem.Title} {problem.Detail}";
    }
}

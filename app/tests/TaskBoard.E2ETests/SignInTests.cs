using Microsoft.Playwright;

namespace TaskBoard.E2ETests;

public sealed class SignInTests(AppFixture app) : BrowserTest(app)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/boards/00000000-0000-0000-0000-000000000001")]
    [InlineData("/no-such-page")]
    public async Task Without_signing_in_every_address_shows_the_sign_in_page(string path)
    {
        await Page.GotoAsync(path);

        await Assertions.Expect(ById("login-submit")).ToBeVisibleAsync();
        await Assertions.Expect(ById("board-tile")).ToHaveCountAsync(0);
        await Assertions.Expect(ById("logout")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_wrong_password_shows_a_message_and_stays_on_the_page()
    {
        await Page.GotoAsync("/");
        await Field("login-email").FillAsync("nobody@example.test");
        await Field("login-password").FillAsync("wrong");
        await Field("login-password").PressAsync("Enter");

        await Assertions.Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Wrong email or password");
        await Assertions.Expect(ById("login-submit")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Signing_out_closes_the_session()
    {
        await SignInAsync();

        await ById("logout").ClickAsync();
        await ById("login-submit").WaitForAsync();
        await Page.GotoAsync("/");

        await Assertions.Expect(ById("login-submit")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task When_the_session_ends_the_next_action_shows_the_sign_in_page()
    {
        await SignInAsync();
        await ById("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await ById("board-title").WaitForAsync();

        await Page.Context.ClearCookiesAsync();
        await Card("Write the redirect map").ClickAsync();

        await Assertions.Expect(ById("login-submit")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task After_sign_in_the_user_lands_on_the_address_they_asked_for()
    {
        await SignInAsync();
        await ById("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await ById("board-title").WaitForAsync();
        var address = Page.Url;
        await ById("logout").ClickAsync();
        await ById("login-submit").WaitForAsync();

        await Page.GotoAsync(address);
        await Field("login-email").FillAsync("bob@example.test");
        await Field("login-password").FillAsync("Passw0rd!");
        await ById("login-submit").ClickAsync();

        await Assertions.Expect(ById("board-title")).ToHaveTextAsync("Website relaunch");
    }
}

using Microsoft.Playwright;
using TaskBoard.Data.Tests;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.Client.Tests;

public class SignInTests(PostgresFixture postgres, BrowserFixture browser) : BrowserTest(postgres, browser)
{
    [Theory]
    [InlineData("")]
    [InlineData("boards/0198c5d4-7a10-7000-8000-000000000000")]
    [InlineData("no/such/page")]
    public async Task Only_the_sign_in_page_shows_without_signing_in(string path)
    {
        await Page.GotoAsync(path);

        await Expect(Page.GetByTestId("login-submit")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("logout")).ToHaveCountAsync(0);
        Assert.Equal("/login", new Uri(Page.Url).AbsolutePath);
    }

    [Fact]
    public async Task A_user_signs_in_sees_their_boards_and_signs_out()
    {
        await Page.GotoAsync("login");
        await FillSignInAsync(Page, Alice, "wrong");
        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Wrong email address or password");

        await FillSignInAsync(Page, Alice, Password);
        await Expect(Page.GetByTestId("board-tile")).ToContainTextAsync("Website relaunch");

        await Page.GetByTestId("logout").ClickAsync();
        await Expect(Page.GetByTestId("login-submit")).ToBeVisibleAsync();
        await Page.GoBackAsync();
        await Expect(Page.GetByTestId("login-submit")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("board-tile")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task After_signing_in_the_user_is_on_the_page_that_they_asked_for()
    {
        await OpenSeededBoardAsync(Page);
        var board = Page.Url;
        await Page.Context.ClearCookiesAsync();

        // The session has ended: the next request leads to the sign-in page, and back again.
        await Card(Page, "Write the redirect map").ClickAsync();
        await Expect(Page.GetByTestId("login-submit")).ToBeVisibleAsync();
        await FillSignInAsync(Page, Alice, Password);

        await Expect(Page.GetByTestId("board-title")).ToHaveTextAsync("Website relaunch");
        Assert.Equal(board, Page.Url);
    }

    [Theory]
    [InlineData("//example.com/")]
    [InlineData("/\\example.com/")]
    [InlineData("https://example.com/")]
    // A browser drops a tab from an address, which leaves two slashes in front.
    [InlineData("/\t/example.com/")]
    public async Task A_link_to_the_sign_in_page_cannot_send_the_user_elsewhere(string returnUrl)
    {
        await Page.GotoAsync($"login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        await FillSignInAsync(Page, Alice, Password);

        await Expect(Page.GetByTestId("board-create")).ToBeVisibleAsync();
        Assert.Equal(Address.ToString(), Page.Url);
    }
}

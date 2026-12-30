using System.Text.RegularExpressions;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2E.Tests;

public partial class SignInAndSeedTests(AppFixture app) : BrowserTest(app)
{
    [GeneratedRegex("/login(\\?.*)?$")]
    private static partial Regex LoginPage();

    [Theory]
    [InlineData("/")]
    [InlineData("/boards/00000000-0000-0000-0000-000000000000")]
    [InlineData("/no-such-page")]
    public async Task A_signed_out_visitor_gets_the_sign_in_page(string path)
    {
        await Page.GotoAsync(path);

        await Expect(Page.GetByTestId("login-submit")).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync(LoginPage());
        await Expect(Page.GetByTestId("logout")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_wrong_password_is_reported_and_Enter_submits_the_form()
    {
        await Page.GotoAsync("/login");
        await Input("login-email").FillAsync("alice@example.test");
        await Input("login-password").FillAsync("wrong");
        await Input("login-password").PressAsync("Enter");
        await Expect(Page.GetByText("Wrong email or password.")).ToBeVisibleAsync();

        await Input("login-password").FillAsync("Passw0rd!");
        await Input("login-password").PressAsync("Enter");
        await Expect(Page.GetByTestId("board-tile").Filter(new() { HasText = "Website relaunch" })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Signing_out_locks_the_board_and_signing_in_returns_to_it()
    {
        await SignIn();
        await Page.GetByTestId("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await Expect(Page.GetByTestId("board-title")).ToHaveTextAsync("Website relaunch");
        var boardUrl = Page.Url;

        await Page.GetByTestId("logout").ClickAsync();
        await Expect(Page.GetByTestId("login-submit")).ToBeVisibleAsync();
        await Page.GotoAsync(boardUrl);
        await Expect(Page.GetByTestId("card")).ToHaveCountAsync(0);

        await Input("login-email").FillAsync("alice@example.test");
        await Input("login-password").FillAsync("Passw0rd!");
        await Page.GetByTestId("login-submit").ClickAsync();

        await Expect(Page).ToHaveURLAsync(boardUrl);
        await Expect(Page.GetByTestId("board-title")).ToHaveTextAsync("Website relaunch");
    }

    [Fact]
    public async Task A_session_that_ends_while_the_board_is_open_leads_back_to_sign_in()
    {
        await SignIn();
        await Page.GetByTestId("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await Expect(Page.GetByTestId("card")).Not.ToHaveCountAsync(0);

        await Page.Context.ClearCookiesAsync();
        await Button("Archived cards").ClickAsync();

        await Expect(Page.GetByTestId("login-submit")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("card")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task The_seeded_board_shows_labels_due_dates_progress_and_people()
    {
        await SignIn("bob");
        await Page.GetByTestId("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();

        await ExpectLists("Backlog", "In progress", "Review", "Done");
        await ExpectCards("In progress", "Design the pricing page", "Move the blog to the new CMS");

        var blog = Card("Move the blog to the new CMS");
        await Expect(blog.Locator(".label")).ToHaveTextAsync(["Development", "Content"]);
        await Expect(blog.Locator(".due--overdue")).ToContainTextAsync("overdue");
        await Expect(blog.Locator(".progress")).ToHaveTextAsync("6 of 9");
        await Expect(blog.Locator(".avatar")).ToHaveTextAsync(["AB", "BL"]);
        await Expect(Card("Design the pricing page").Locator(".due--overdue")).ToHaveCountAsync(0);

        // Bob is a member, not the owner.
        await Expect(IconButton("Board actions")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task The_links_back_to_the_overview_work()
    {
        await SignIn();
        var overview = Page.GetByTestId("board-create");

        await Page.GetByTestId("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await Expect(Page.GetByTestId("board-title")).ToBeVisibleAsync();
        await Page.Locator(".app-brand").ClickAsync();
        await Expect(overview).ToBeVisibleAsync();

        foreach (var deadEnd in new[] { "/no-such-page", "/boards/00000000-0000-0000-0000-000000000000" })
        {
            await Page.GotoAsync(deadEnd);
            await Page.Locator("fluent-anchor-button", new() { HasTextString = "Go to your boards" }).ClickAsync();
            await Expect(overview).ToBeVisibleAsync();
        }
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_cannot_open_the_board()
    {
        await SignIn();
        await Page.GetByTestId("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await Expect(Page.GetByTestId("card")).Not.ToHaveCountAsync(0);
        var boardUrl = Page.Url;

        var carol = await NewBrowser();
        await SignIn(carol, "carol");
        await Expect(carol.GetByTestId("board-create")).ToBeVisibleAsync();
        await Expect(carol.GetByTestId("board-tile").Filter(new() { HasText = "Website relaunch" })).ToHaveCountAsync(0);
        await carol.GotoAsync(boardUrl);

        await Expect(carol.GetByText("you have no access to it")).ToBeVisibleAsync();
        await Expect(carol.GetByTestId("card")).ToHaveCountAsync(0);
    }
}

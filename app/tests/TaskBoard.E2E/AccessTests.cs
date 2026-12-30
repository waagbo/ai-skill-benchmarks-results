using System.Text.RegularExpressions;

namespace TaskBoard.E2E;

[Collection(BrowserCollection.Name)]
public sealed partial class AccessTests(Browser browser)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/boards/00000000-0000-0000-0000-000000000000")]
    [InlineData("/no-such-page")]
    public async Task A_visitor_only_gets_the_sign_in_page(string address)
    {
        var page = await browser.VisitorAsync();

        await page.GotoAsync(address);

        await Expect(page.GetByTestId("login-submit")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(LoginAddress());
        await Expect(page.GetByTestId("logout")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_wrong_password_is_reported_and_signing_out_closes_the_app()
    {
        var page = await browser.VisitorAsync();
        await page.GotoAsync("/");

        await page.SignInAsync(AppPage.Alice, "not the password");
        await Expect(page.GetByText("Incorrect email or password")).ToBeVisibleAsync();

        await page.SignInAsync(AppPage.Alice);
        await page.GetByTestId("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await Expect(page.GetByTestId("board-title")).ToHaveTextAsync("Website relaunch");
        var board = page.Url;

        await page.GetByTestId("logout").ClickAsync();
        await Expect(page.GetByTestId("login-submit")).ToBeVisibleAsync();

        await page.GotoAsync(board);
        await Expect(page.GetByTestId("login-submit")).ToBeVisibleAsync();
        await Expect(page.GetByTestId("card")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task The_owner_shares_a_board_and_takes_it_back()
    {
        var alice = await browser.SignedInAsync(AppPage.Alice);
        var name = await alice.CreateBoardAsync();
        var address = alice.Url;

        var carol = await browser.SignedInAsync(AppPage.Carol);
        await carol.GotoAsync(address);
        await Expect(carol.GetByText("Board not found")).ToBeVisibleAsync();

        await alice.Button("Members").ClickAsync();
        await alice.GetByRole(AriaRole.Textbox, new() { Name = "Add a member by email address" }).FillAsync(AppPage.Carol);
        await alice.Button("Add member").ClickAsync();
        await Expect(alice.Locator("[aria-label=\"Remove Carol Dahl\"]")).ToBeVisibleAsync();
        await Expect(alice.GetByRole(AriaRole.Textbox, new() { Name = "Add a member by email address" }))
            .ToHaveValueAsync("");

        await carol.GotoAsync("/");
        await carol.GetByTestId("board-tile").Filter(new() { HasText = name }).ClickAsync();
        await Expect(carol.GetByTestId("board-title")).ToHaveTextAsync(name);
        await Expect(carol.Locator("[aria-label=\"Board actions\"]")).ToHaveCountAsync(0);
        await carol.Button("Members").ClickAsync();
        await Expect(carol.GetByText("Only the owner of the board")).ToBeVisibleAsync();

        await alice.Locator("[aria-label=\"Remove Carol Dahl\"]").ClickAsync();
        await alice.Locator("fluent-dialog").Last.Button("Remove").ClickAsync();
        await Expect(alice.Locator("[aria-label=\"Remove Carol Dahl\"]")).ToHaveCountAsync(0);

        await carol.ReloadAsync();
        await Expect(carol.GetByText("Board not found")).ToBeVisibleAsync();

        await alice.Button("Close").ClickAsync();
        await alice.DeleteBoardAsync();
    }

    [GeneratedRegex("/login")]
    private static partial Regex LoginAddress();
}

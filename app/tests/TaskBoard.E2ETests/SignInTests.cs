using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2ETests;

public class SignInTests(RunningApp app) : BrowserTest(app)
{
    [Theory]
    [InlineData("")]
    [InlineData("boards/11111111-1111-1111-1111-111111111111")]
    [InlineData("no-such-page")]
    public async Task Without_signing_in_there_is_only_the_sign_in_page(string path)
    {
        await Page.GotoAsync(path);

        await Expect(Id("login-submit")).ToBeVisibleAsync();
        await Expect(Id("board-title")).ToHaveCountAsync(0);
        await Expect(Id("board-tile")).ToHaveCountAsync(0);
        await Expect(Id("logout")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_wrong_password_is_refused_with_a_message()
    {
        await SignInAsync(Alice, "not-it");

        await Expect(Page.GetByText("Sign-in failed")).ToBeVisibleAsync();
        await Expect(Id("board-tile")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Enter_signs_in_and_returns_to_the_board_that_was_asked_for()
    {
        await OpenSeededBoardAsync();
        var board = Page.Url;
        await Id("logout").ClickAsync();
        await Expect(Id("login-submit")).ToBeVisibleAsync();

        await Page.GotoAsync(board);
        await Input("login-email").FillAsync(Alice);
        await Input("login-password").FillAsync("Passw0rd!");
        await Input("login-password").PressAsync("Enter");

        await Expect(Id("board-title")).ToHaveTextAsync("Website relaunch");
    }

    [Fact]
    public async Task After_signing_out_the_board_is_closed()
    {
        await OpenSeededBoardAsync();
        var board = Page.Url;

        await Id("logout").ClickAsync();

        await Expect(Id("login-submit")).ToBeVisibleAsync();
        await Page.GotoAsync(board);
        await Expect(Id("login-submit")).ToBeVisibleAsync();
        await Expect(Id("board-title")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_person_who_is_not_a_member_does_not_see_the_board()
    {
        await OpenSeededBoardAsync();
        var board = Page.Url;
        await Id("logout").ClickAsync();

        await SignInAsync(Carol);
        await Expect(Page.GetByText("You are not a member of any board yet.")).ToBeVisibleAsync();
        await Page.GotoAsync(board);

        await Expect(Page.GetByText("Board not found")).ToBeVisibleAsync();
        await Expect(Id("list")).ToHaveCountAsync(0);
    }
}

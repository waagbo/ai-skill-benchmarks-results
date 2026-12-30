using TaskBoard.TestSupport;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2E;

public class SignInTests(Postgres postgres) : BrowserTest(postgres)
{
    [Fact]
    public async Task Without_signing_in_there_is_only_the_sign_in_page_which_then_leads_on()
    {
        await Page.GotoAsync(BaseUrl + "/");
        await Expect(Id("login-submit")).ToBeVisibleAsync();
        await Expect(Id("board-tile")).ToHaveCountAsync(0);

        await Field("login-email").FillAsync("alice@example.test");
        await Field("login-password").FillAsync("wrong");
        await Field("login-password").PressAsync("Enter");
        await Expect(Page.GetByRole(Microsoft.Playwright.AriaRole.Alert)).ToHaveTextAsync("The email address or password is wrong.");

        await Field("login-password").FillAsync("Passw0rd!");
        await Field("login-password").PressAsync("Enter");
        await Id("board-tile").ClickAsync();
        await Expect(Id("board-title")).ToHaveTextAsync("Website relaunch");

        var boardUrl = Page.Url;
        await Id("logout").ClickAsync();
        await Expect(Id("login-submit")).ToBeVisibleAsync();
        await Page.GotoAsync(boardUrl);
        await Expect(Id("login-submit")).ToBeVisibleAsync();
        await Expect(Id("card")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_user_without_boards_creates_one_adds_a_list_and_a_card_that_stay_after_a_reload()
    {
        await SignInAsync("carol");
        await Expect(Page.GetByText("You have no boards yet.")).ToBeVisibleAsync();
        await Id("board-create").ClickAsync();
        await Field("board-name-input").FillAsync("Garden");
        await Id("board-create-submit").ClickAsync();
        await Expect(Id("board-title")).ToHaveTextAsync("Garden");

        await Id("list-add").ClickAsync();
        await Field("list-name-input").FillAsync("Spring");
        await Id("list-add-submit").ClickAsync();
        await List("Spring").GetByTestId("card-add").ClickAsync();
        await Field("card-title-input").FillAsync("Sow peas");
        await Field("card-title-input").PressAsync("Enter");
        await Expect(Card("Sow peas")).ToBeVisibleAsync();

        await Page.ReloadAsync();
        await AssertCardsAsync("Spring", "Sow peas");
    }
}

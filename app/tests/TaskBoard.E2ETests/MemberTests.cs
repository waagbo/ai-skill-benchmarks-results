using Microsoft.Playwright;

namespace TaskBoard.E2ETests;

public sealed class MemberTests(AppFixture app) : BrowserTest(app)
{
    [Fact]
    public async Task The_owner_adds_and_removes_a_member_who_sees_the_board_only_in_between()
    {
        var board = await NewBoardAsync();
        var address = Page.Url;
        await using var other = await App.Browser.NewContextAsync(new() { BaseURL = App.BaseUrl });
        var bob = await other.NewPageAsync();
        await bob.GotoAsync(address);
        await bob.GetByTestId("login-email").Locator("input").FillAsync("bob@example.test");
        await bob.GetByTestId("login-password").Locator("input").FillAsync("Passw0rd!");
        await bob.GetByTestId("login-submit").ClickAsync();
        await Assertions.Expect(bob.GetByRole(AriaRole.Alert)).ToContainTextAsync("not a member");

        await Button("Members").ClickAsync();
        await TextBox("Add a member by email").FillAsync("nobody@example.test");
        await TextBox("Add a member by email").PressAsync("Enter");
        await Assertions.Expect(Page.GetByRole(AriaRole.Alert)).ToHaveTextAsync("No user has that email address.");
        await TextBox("Add a member by email").FillAsync("bob@example.test");
        await Button("Add").ClickAsync();
        await Assertions.Expect(Page.GetByText("bob@example.test")).ToBeVisibleAsync();

        await bob.ReloadAsync();
        await Assertions.Expect(bob.GetByTestId("board-title")).ToHaveTextAsync(board);
        // A member gets no owner controls.
        await Assertions.Expect(bob.Locator("fluent-button[title=\"Board actions\"]")).ToHaveCountAsync(0);
        await bob.Locator("fluent-button").Filter(new() { HasText = "Members" }).ClickAsync();
        await Assertions.Expect(bob.GetByText("Only the owner of the board can add or remove members.")).ToBeVisibleAsync();

        await IconButton("Remove Bob Lind").ClickAsync();
        await Assertions.Expect(Page.GetByText("bob@example.test")).ToHaveCountAsync(0);
        await bob.ReloadAsync();
        await Assertions.Expect(bob.GetByRole(AriaRole.Alert)).ToContainTextAsync("not a member");
    }

    [Fact]
    public async Task The_owner_deletes_a_board_after_confirming()
    {
        var board = await NewBoardAsync(("To do", ["a"]));
        var tile = ById("board-tile").Filter(new() { HasText = board });

        await IconButton("Board actions").ClickAsync();
        await MenuItem("Delete board").ClickAsync();
        await Button("Cancel").ClickAsync();
        await Assertions.Expect(ById("board-title")).ToHaveTextAsync(board);

        await IconButton("Board actions").ClickAsync();
        await MenuItem("Delete board").ClickAsync();
        await Button("Delete board").ClickAsync();

        await ById("board-create").WaitForAsync();
        await Assertions.Expect(tile).ToHaveCountAsync(0);
    }
}

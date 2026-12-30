using TaskBoard.Data.Tests;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.Client.Tests;

public class MemberTests(PostgresFixture postgres, BrowserFixture browser) : BrowserTest(postgres, browser)
{
    [Fact]
    public async Task The_owner_adds_and_removes_a_member()
    {
        await OpenSeededBoardAsync(Page);
        await Button(Page.Locator(".board-header"), "Members").ClickAsync();
        var dialog = Page.Locator("fluent-dialog");
        var email = dialog.Locator(".add-member input");

        await email.FillAsync("nobody@example.test");
        await email.PressAsync("Enter");
        await Expect(dialog).ToContainTextAsync("No user has this email address.");

        await email.FillAsync(Carol);
        await Button(dialog, "Add member").ClickAsync();
        await Expect(dialog.Locator(".member-list li")).ToContainTextAsync(["Alice Berg", "Bob Lind", "Carol Dahl"]);

        var carols = await NewPageAsync();
        await OpenSeededBoardAsync(carols, Carol);

        await dialog.GetByLabel("Remove Carol Dahl").ClickAsync();
        // The question takes the place of the button, and the focus goes with it.
        await Expect(Button(dialog, "Keep")).ToBeFocusedAsync();
        await Button(dialog, "Confirm removal").ClickAsync();
        await Expect(dialog.Locator(".member-list li")).ToHaveCountAsync(2);
        await Expect(dialog.GetByLabel("Close")).ToBeFocusedAsync();

        // Carol's page is still open. What Carol does next is refused.
        await Card(carols, "Write the redirect map").ClickAsync();
        await Expect(carols.GetByTestId("card-dialog")).ToContainTextAsync("no longer have access");
        await carols.ReloadAsync();
        await Expect(carols.GetByRole(Microsoft.Playwright.AriaRole.Heading, new() { Name = "Board not found" }))
            .ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_change_of_the_members_waits_for_the_one_before_it()
    {
        await OpenSeededBoardAsync(Page);
        await Button(Page.Locator(".board-header"), "Members").ClickAsync();
        var dialog = Page.Locator("fluent-dialog");
        await dialog.GetByLabel("Remove Bob Lind").ClickAsync();
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/members", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });

        await dialog.Locator(".add-member input").FillAsync(Carol);
        await Button(dialog, "Add member").ClickAsync();

        // A button that does nothing would look like a removal that was lost.
        await Expect(Button(dialog, "Confirm removal")).ToHaveAttributeAsync("disabled", "");
        release.SetResult();
        await Expect(dialog.Locator(".member-list li")).ToHaveCountAsync(3);
    }

    [Fact]
    public async Task A_member_who_is_not_the_owner_can_only_see_the_members()
    {
        await OpenSeededBoardAsync(Page, Bob);

        await Page.GetByLabel("Board actions").ClickAsync();
        await Expect(Page.Locator("fluent-menu-item:visible")).ToHaveTextAsync(["Archived cards"]);
        await Page.Keyboard.PressAsync("Escape");

        await Button(Page.Locator(".board-header"), "Members").ClickAsync();
        var dialog = Page.Locator("fluent-dialog");
        await Expect(dialog.Locator(".member-list li")).ToHaveCountAsync(2);
        await Expect(dialog).ToContainTextAsync("Only the owner of the board can add and remove members.");
        await Expect(dialog.Locator(".add-member")).ToHaveCountAsync(0);
        await Expect(dialog.GetByLabel("Remove Alice Berg")).ToHaveCountAsync(0);
    }
}

using Microsoft.Playwright;
using TaskBoard.TestSupport;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2E;

public class CardDialogTests(Postgres postgres) : BrowserTest(postgres)
{
    [Fact]
    public async Task Every_field_is_edited_and_stays_after_a_reload()
    {
        await OpenBoardAsync();
        await OpenCardAsync("Write the redirect map");

        await Field("card-dialog-title").FillAsync("Map the redirects");
        await Field("card-dialog-description").FillAsync("Old address, new address.");
        await ChooseAsync(Id("card-dialog-list"), "Review");
        await Field("card-dialog-due").FillAsync("2027-02-01");
        await Button("Add an item").ClickAsync();
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "New item" }).FillAsync("List the old pages");
        await Page.Keyboard.PressAsync("Enter");
        await Checkbox("List the old pages").ClickAsync();
        // Typed but not added: Save takes it along.
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "New item" }).FillAsync("Check the links");
        await Button("Add a label").ClickAsync();
        await Checkbox("Design").ClickAsync();
        await Button("Assign a member").ClickAsync();
        await Checkbox("Bob Lind").ClickAsync();
        await Id("card-dialog-save").ClickAsync();
        await Expect(Id("card-dialog")).ToHaveCountAsync(0);

        await Page.ReloadAsync();
        await AssertCardsAsync("Review", "Accessibility audit", "Contact form with spam filter", "Map the redirects");
        var card = Card("Map the redirects");
        await Expect(card).ToContainTextAsync("1 Feb");
        await Expect(card).ToContainTextAsync("1 of 2");
        await Expect(card).ToContainTextAsync("Design");
        await Expect(card.Locator("fluent-avatar")).ToHaveCountAsync(1);
        await OpenCardAsync("Map the redirects");
        await Expect(Field("card-dialog-description")).ToHaveValueAsync("Old address, new address.");
    }

    [Fact]
    public async Task A_card_is_removed()
    {
        await OpenBoardAsync();
        await OpenCardAsync("Write the redirect map");

        await Id("card-dialog-remove").ClickAsync();

        await Expect(Id("card-dialog")).ToHaveCountAsync(0);
        await Page.ReloadAsync();
        await AssertCardsAsync("Backlog", "Choose an analytics tool", "Collect customer quotes");
    }

    [Fact]
    public async Task Closing_with_changes_asks_first()
    {
        await OpenBoardAsync();
        await OpenCardAsync("Write the redirect map");
        await Field("card-dialog-title").FillAsync("Half typed");

        await Field("card-dialog-title").PressAsync("Escape");
        await Button("Keep editing").ClickAsync();
        await Expect(Field("card-dialog-title")).ToHaveValueAsync("Half typed");
        await Button("Cancel").ClickAsync();
        await Button("Discard").ClickAsync();

        await Expect(Id("card-dialog")).ToHaveCountAsync(0);
        await Expect(Card("Write the redirect map")).ToBeVisibleAsync();
        // Without changes it just closes.
        await OpenCardAsync("Write the redirect map");
        await Field("card-dialog-title").PressAsync("Escape");
        await Expect(Id("card-dialog")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task While_saving_the_dialog_is_locked_and_after_a_failure_the_input_is_still_there()
    {
        await OpenBoardAsync();
        await OpenCardAsync("Write the redirect map");
        await Field("card-dialog-title").FillAsync("Kept");
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/cards/*", async route =>
        {
            await release.Task;
            await route.AbortAsync();
        });
        await Id("card-dialog-save").ClickAsync();

        await Expect(Field("card-dialog-title")).ToBeDisabledAsync();
        await Expect(Button("Cancel")).ToHaveAttributeAsync("disabled", "");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Id("card-dialog")).ToBeVisibleAsync();

        release.SetResult();
        await Expect(Id("card-dialog").GetByRole(AriaRole.Alert)).ToContainTextAsync("could not be reached");
        await Expect(Field("card-dialog-title")).ToHaveValueAsync("Kept");
        await Expect(Field("card-dialog-title")).ToBeEnabledAsync();
    }

    [Fact]
    public async Task A_change_by_someone_else_is_not_overwritten_and_the_card_can_be_reloaded()
    {
        await OpenBoardAsync();
        var bob = await NewPageAsync();
        await OpenBoardAsync("bob", bob);
        await OpenCardAsync("Write the redirect map");
        await OpenCardAsync("Write the redirect map", bob);

        await Field("card-dialog-title", bob).FillAsync("Bob was first");
        await Id("card-dialog-save", bob).ClickAsync();
        await Expect(Card("Bob was first", bob)).ToBeVisibleAsync();
        await Field("card-dialog-title").FillAsync("Alice was second");
        await Id("card-dialog-save").ClickAsync();

        await Expect(Id("card-dialog").GetByRole(AriaRole.Alert)).ToContainTextAsync("Someone else changed this card");
        await Expect(Field("card-dialog-title")).ToHaveValueAsync("Alice was second");
        await Button("Reload the card (discards your changes)").ClickAsync();
        await Expect(Field("card-dialog-title")).ToHaveValueAsync("Bob was first");
    }

    [Fact]
    public async Task A_member_adds_and_renames_a_label_without_losing_the_draft()
    {
        await OpenBoardAsync("bob");
        await OpenCardAsync("Write the redirect map");
        await Field("card-dialog-title").FillAsync("Still a draft");
        await Button("Add a label").ClickAsync();

        await Page.GetByRole(AriaRole.Textbox, new() { Name = "New label" }).FillAsync("Urgent");
        await ChooseAsync(Id("card-dialog").Locator("fluent-field").Filter(new() { HasText = "Colour" }).Locator("fluent-dropdown"), "Pink");
        await Button("Create label").ClickAsync();
        await Expect(Checkbox("Urgent")).ToHaveJSPropertyAsync("checked", true);
        await Button("Rename label Urgent").ClickAsync();
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Rename label" }).FillAsync("Now");
        await Button("Save label").ClickAsync();

        await Expect(Checkbox("Now")).ToHaveJSPropertyAsync("checked", true);
        await Expect(Field("card-dialog-title")).ToHaveValueAsync("Still a draft");
        await Id("card-dialog-save").ClickAsync();
        await Expect(Card("Still a draft")).ToContainTextAsync("Now");
    }
}

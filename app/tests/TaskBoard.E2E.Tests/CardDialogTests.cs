using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2E.Tests;

public class CardDialogTests(AppFixture app) : BrowserTest(app)
{
    [Fact]
    public async Task Every_field_of_a_card_is_edited_and_saved()
    {
        await NewBoard("To do");
        await AddCards("To do", "Draft");
        await OpenCard("Draft");

        await Input("card-dialog-title").FillAsync("Final");
        await Page.Locator("[data-testid=card-dialog-description] textarea").FillAsync("Two\nlines");
        await Input("card-dialog-due").FillAsync("03/02/2027");
        await Input("card-dialog-due").PressAsync("Tab");

        await AddChecklistItems("write", "read", "throw away");
        await Page.Locator("fluent-checkbox").First.ClickAsync();
        await IconButton("Remove item throw away").ClickAsync();
        await Expect(Dialog.GetByText("1 of 2")).ToBeVisibleAsync();

        await Button("Add a label").ClickAsync();
        await Page.GetByRole(Microsoft.Playwright.AriaRole.Textbox, new() { Name = "New label" }).FillAsync("Urgnt");
        await Page.Locator(".swatches fluent-toggle-button", new() { HasTextString = "Pink" }).ClickAsync();
        await Button("Create label").ClickAsync();
        await IconButton("Rename label Urgnt").ClickAsync();
        await Page.Locator("fluent-text-input[aria-label=\"Label name\"] input").FillAsync("Urgent");
        await Button("Save name").ClickAsync();
        await Expect(Dialog.Locator(".card-labels .label")).ToHaveTextAsync(["Urgent"]);

        await Button("Assign a member").ClickAsync();
        await Page.Locator("[aria-label=Members] fluent-checkbox").ClickAsync();
        await Expect(Dialog.Locator(".people li")).ToContainTextAsync("Alice Berg");

        await SaveCard();
        await Page.ReloadAsync();

        var card = Card("Final");
        await Expect(card.Locator(".label--pink")).ToHaveTextAsync("Urgent");
        await Expect(card.Locator(".due")).ToHaveTextAsync("3 Feb");
        await Expect(card.Locator(".progress")).ToHaveTextAsync("1 of 2");
        await Expect(card.Locator(".avatar")).ToHaveTextAsync("AB");

        await OpenCard("Final");
        await Expect(Page.Locator("[data-testid=card-dialog-description] textarea")).ToHaveValueAsync("Two\nlines");
        await Expect(Input("card-dialog-due")).ToHaveValueAsync("03/02/2027");
        await Expect(Dialog.Locator(".checklist li")).ToHaveTextAsync(["write", "read"]);
    }

    [Fact]
    public async Task Cancel_and_Escape_keep_the_card_as_it_was()
    {
        await NewBoard("To do");
        await AddCards("To do", "Original");

        await OpenCard("Original");
        await Input("card-dialog-title").FillAsync("Changed");
        await Button("Cancel").ClickAsync();
        await Expect(Dialog).ToHaveCountAsync(0);

        // The card opens from the keyboard, and Escape closes the dialog.
        await Card("Original").PressAsync("Enter");
        await Expect(Input("card-dialog-title")).ToHaveValueAsync("Original");
        await Input("card-dialog-title").FillAsync("Changed");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Dialog).ToHaveCountAsync(0);

        await Page.ReloadAsync();
        await ExpectCards("To do", "Original");
    }

    [Fact]
    public async Task A_card_is_not_saved_without_a_title()
    {
        await NewBoard("To do");
        await AddCards("To do", "Named");
        await OpenCard("Named");

        await Input("card-dialog-title").FillAsync("");
        await Page.GetByTestId("card-dialog-save").ClickAsync();

        await Expect(Dialog.GetByText("The title is required.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_removed_card_can_be_restored_from_the_archive()
    {
        await NewBoard("To do");
        await AddCards("To do", "first", "second", "third");

        await OpenCard("second");
        await Page.GetByTestId("card-dialog-remove").ClickAsync();
        await ExpectCards("To do", "first", "third");
        await Page.ReloadAsync();
        await ExpectCards("To do", "first", "third");

        await Button("Archived cards").ClickAsync();
        await IconButton("Restore second").ClickAsync();
        await Expect(Page.GetByText("No card is archived.")).ToBeVisibleAsync();
        await Button("Close").ClickAsync();

        await ExpectCards("To do", "first", "second", "third");
    }

    [Fact]
    public async Task A_save_that_finishes_late_leaves_the_next_card_open()
    {
        await NewBoard("To do");
        await AddCards("To do", "Slow", "Next");
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/api/boards/*/cards/*", async route =>
        {
            if (route.Request.Method == "PUT")
            {
                await release.Task;
            }

            await route.ContinueAsync();
        });

        await OpenCard("Slow");
        await Input("card-dialog-title").FillAsync("Saved slowly");
        await Page.GetByTestId("card-dialog-save").ClickAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Dialog).ToHaveCountAsync(0);
        await OpenCard("Next");
        await Input("card-dialog-title").FillAsync("Half typed");
        release.SetResult();

        await Expect(Card("Saved slowly")).ToBeVisibleAsync();
        await Expect(Input("card-dialog-title")).ToHaveValueAsync("Half typed");
    }

    // Typed key by key, as a person does: filling a field replaces what is left in it and hides mistakes.
    [Fact]
    public async Task Fields_that_stay_open_are_empty_again_after_Enter()
    {
        await NewBoard("To do");
        await AddCards("To do", "Task");
        await OpenCard("Task");

        await Button("Add an item").ClickAsync();
        var item = Page.Locator("fluent-text-input[aria-label=\"New checklist item\"] input");
        foreach (var text in new[] { "first", "second" })
        {
            await Expect(item).ToBeFocusedAsync();
            await item.PressSequentiallyAsync(text);
            await item.PressAsync("Enter");
            await Expect(item).ToHaveValueAsync("");
        }

        await Expect(Dialog.Locator(".checklist li")).ToHaveTextAsync(["first", "second"]);

        await Button("Add a label").ClickAsync();
        var label = Page.GetByRole(Microsoft.Playwright.AriaRole.Textbox, new() { Name = "New label" });
        foreach (var text in new[] { "one", "two" })
        {
            await label.PressSequentiallyAsync(text);
            await label.PressAsync("Enter");
            await Expect(Dialog.Locator(".card-labels .label", new() { HasTextString = text })).ToHaveCountAsync(1);
            await Expect(label).ToHaveValueAsync("");
            await Expect(label).ToBeFocusedAsync();
        }

        await SaveCard();
        await OpenCard("Task");
        await Expect(Dialog.Locator(".checklist li")).ToHaveTextAsync(["first", "second"]);
        await Expect(Dialog.Locator(".card-labels .label")).ToHaveTextAsync(["one", "two"]);
    }

    private async Task AddChecklistItems(params string[] items)
    {
        await Button("Add an item").ClickAsync();
        var input = Page.Locator("fluent-text-input[aria-label=\"New checklist item\"] input");
        foreach (var item in items)
        {
            await input.FillAsync(item);
            await input.PressAsync("Enter");
            await Expect(Dialog.Locator(".checklist li", new() { HasTextString = item })).ToBeVisibleAsync();
        }
    }
}

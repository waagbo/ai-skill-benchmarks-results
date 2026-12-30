using System.Text.RegularExpressions;
using Microsoft.Playwright;
using TaskBoard.Data.Tests;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.Client.Tests;

public class CardDialogTests(PostgresFixture postgres, BrowserFixture browser) : BrowserTest(postgres, browser)
{
    [Fact]
    public async Task All_fields_of_a_card_can_be_edited_and_are_saved()
    {
        await OpenSeededBoardAsync(Page);
        var dialog = await OpenCardAsync(Page, "Write the redirect map");
        var due = DateOnly.FromDateTime(DateTime.Today).AddDays(40);

        await dialog.GetByTestId("card-dialog-title").Locator("input").FillAsync("Map the old addresses");
        await dialog.GetByTestId("card-dialog-description").Locator("textarea").FillAsync("All of them.");
        await dialog.GetByTestId("card-dialog-list").ClickAsync();
        await dialog.Locator("fluent-option", new() { HasText = "Review" }).ClickAsync();
        await dialog.Locator("input[type=date]").FillAsync(due.ToString("yyyy-MM-dd"));

        await Button(dialog, "Add an item").ClickAsync();
        var newItem = dialog.GetByLabel("New checklist item").Locator("input");
        foreach (var text in new[] { "Collect", "Check", "Publish" })
        {
            await newItem.FillAsync(text);
            await newItem.PressAsync("Enter");
        }

        // Typed but not added: it is saved too.
        await newItem.FillAsync("Announce");
        await dialog.Locator("fluent-checkbox[aria-label=Collect]").ClickAsync();
        await dialog.GetByLabel("Rename item Check").ClickAsync();
        var itemText = dialog.GetByLabel("Text of the item").Locator("input");
        await itemText.FillAsync("Test");
        await itemText.PressAsync("Enter");
        await dialog.GetByLabel("Remove item Publish").ClickAsync();
        await Expect(dialog.Locator(".checklist-count")).ToHaveTextAsync("1 of 2");

        // What is picked shows at once, before the card is saved.
        var chips = dialog.Locator(".chips .label");
        await Button(dialog, "Add a label").ClickAsync();
        await dialog.Locator("fluent-checkbox[aria-label=Content]").ClickAsync();
        await Expect(chips).ToHaveCountAsync(0);
        await dialog.Locator("fluent-checkbox[aria-label=Design]").ClickAsync();
        await Expect(chips).ToHaveTextAsync(["Design"]);
        await dialog.Locator(".new-label input").FillAsync("Urgent");
        await Button(dialog, "Create label").ClickAsync();
        await Expect(chips).ToHaveTextAsync(["Design", "Urgent"]);
        await dialog.GetByLabel("Rename label Urgent").ClickAsync();
        var labelName = dialog.GetByLabel("Name of the label").Locator("input");
        await labelName.FillAsync("Soon");
        await labelName.PressAsync("Enter");
        await Expect(chips).ToHaveTextAsync(["Design", "Soon"]);

        await Button(dialog, "Assign a member").ClickAsync();
        await dialog.Locator("fluent-checkbox[aria-label=\"Bob Lind\"]").ClickAsync();
        await Expect(dialog.Locator(".card-side .people li")).ToContainTextAsync(["Bob Lind"]);

        await dialog.GetByTestId("card-dialog-save").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        await Page.ReloadAsync();

        await ExpectCardsAsync(
            Page, "Review", "Accessibility audit", "Contact form with spam filter", "Map the old addresses");
        var card = Card(Page, "Map the old addresses");
        await Expect(card.Locator(".label")).ToHaveTextAsync(["Design", "Soon"]);
        await Expect(card.Locator(".checklist-badge")).ToContainTextAsync("1 of 3");
        await Expect(card.Locator("fluent-avatar")).ToHaveCountAsync(1);

        dialog = await OpenCardAsync(Page, "Map the old addresses");
        await Expect(dialog.GetByTestId("card-dialog-description").Locator("textarea")).ToHaveValueAsync("All of them.");
        await Expect(dialog.Locator("input[type=date]")).ToHaveValueAsync(due.ToString("yyyy-MM-dd"));
        await Expect(dialog.Locator(".item-text")).ToHaveTextAsync(["Collect", "Test", "Announce"]);
    }

    [Fact]
    public async Task Unsaved_changes_are_not_dropped_without_asking()
    {
        await OpenSeededBoardAsync(Page);
        var dialog = await OpenCardAsync(Page, "Design the pricing page");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);

        dialog = await OpenCardAsync(Page, "Design the pricing page");
        var title = dialog.GetByTestId("card-dialog-title").Locator("input");
        await title.FillAsync("Changed");

        // A click beside the dialog leaves it open.
        await Page.Mouse.ClickAsync(10, 400);
        await Expect(title).ToHaveValueAsync("Changed");

        await Page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToContainTextAsync("Discard your unsaved changes?");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(dialog).Not.ToContainTextAsync("Discard your unsaved changes?");
        await Expect(title).ToHaveValueAsync("Changed");

        await Page.GoBackAsync();
        await Expect(dialog).ToContainTextAsync("Discard your unsaved changes?");
        await Button(dialog, "Keep editing").ClickAsync();

        await Button(dialog, "Cancel").ClickAsync();
        await Button(dialog, "Discard changes").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(Card(Page, "Design the pricing page")).ToBeVisibleAsync();

        // Removing the card would lose the changes too.
        dialog = await OpenCardAsync(Page, "Design the pricing page");
        await dialog.GetByTestId("card-dialog-title").Locator("input").FillAsync("Changed");
        await dialog.GetByTestId("card-dialog-remove").ClickAsync();
        await Expect(dialog).ToContainTextAsync("Your unsaved changes are lost.");
        await Button(dialog, "Keep editing").ClickAsync();
        await Expect(dialog.GetByTestId("card-dialog-remove")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Escape_asks_also_when_what_had_the_focus_is_gone()
    {
        await OpenSeededBoardAsync(Page);
        var dialog = await OpenCardAsync(Page, "Design the pricing page");

        // Each of these takes away the button that had the focus.
        await dialog.GetByLabel("Remove item Review with sales").ClickAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToContainTextAsync("Discard your unsaved changes?");
        await Button(dialog, "Keep editing").ClickAsync();

        await dialog.GetByLabel("Clear due date").ClickAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToContainTextAsync("Discard your unsaved changes?");
    }

    [Fact]
    public async Task A_due_date_can_be_typed_over()
    {
        await OpenSeededBoardAsync(Page);
        var dialog = await OpenCardAsync(Page, "Design the pricing page");
        var date = dialog.Locator("input[type=date]");

        // With a leading zero, which is not yet a date on its own.
        await date.ClickAsync(new() { Position = new() { X = 15, Y = 15 } });
        await Page.Keyboard.TypeAsync("05");

        await Expect(date).ToHaveValueAsync(new Regex(@"^\d{4}-(05-\d{2}|\d{2}-05)$"));
    }

    [Fact]
    public async Task A_date_that_is_only_partly_there_is_not_saved_without_a_word()
    {
        await OpenSeededBoardAsync(Page);
        var dialog = await OpenCardAsync(Page, "Design the pricing page");

        await dialog.Locator("input[type=date]").ClickAsync(new() { Position = new() { X = 15, Y = 15 } });
        await Page.Keyboard.PressAsync("Delete");
        await dialog.GetByTestId("card-dialog-save").ClickAsync();

        await Expect(dialog.GetByRole(AriaRole.Alert)).ToContainTextAsync("Enter the whole due date");
    }

    [Fact]
    public async Task A_save_that_is_under_way_cannot_be_discarded()
    {
        await OpenSeededBoardAsync(Page);
        var dialog = await OpenCardAsync(Page, "Write the redirect map");
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/cards/*", async route =>
        {
            if (route.Request.Method == "PUT")
            {
                await release.Task;
            }

            await route.ContinueAsync();
        });
        await dialog.GetByTestId("card-dialog-title").Locator("input").FillAsync("Redirects");

        await dialog.GetByTestId("card-dialog-save").ClickAsync();

        await Expect(Button(dialog, "Cancel")).ToHaveAttributeAsync("disabled", "");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(dialog).Not.ToContainTextAsync("Discard your unsaved changes?");
        release.SetResult();
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(Card(Page, "Redirects")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_reload_that_fails_keeps_the_edits()
    {
        await OpenSeededBoardAsync(Page);
        var bobs = await NewPageAsync();
        await OpenSeededBoardAsync(bobs, Bob);
        var alice = await OpenCardAsync(Page, "Design the pricing page");
        var bob = await OpenCardAsync(bobs, "Design the pricing page");
        await bob.GetByTestId("card-dialog-title").Locator("input").FillAsync("Bob's title");
        await bob.GetByTestId("card-dialog-save").ClickAsync();
        await Expect(bob).ToHaveCountAsync(0);
        var title = alice.GetByTestId("card-dialog-title").Locator("input");
        await title.FillAsync("Alice's title");
        await alice.GetByTestId("card-dialog-save").ClickAsync();

        await Page.RouteAsync("**/api/**", route => route.AbortAsync());
        await Button(alice, "Reload").ClickAsync();

        await Expect(alice.GetByRole(AriaRole.Alert)).ToContainTextAsync("Could not reach the server");
        await Expect(title).ToHaveValueAsync("Alice's title");
        await Page.UnrouteAsync("**/api/**");
        await Button(alice, "Reload").ClickAsync();
        await Expect(title).ToHaveValueAsync("Bob's title");
    }

    [Fact]
    public async Task A_due_date_can_be_cleared()
    {
        await OpenSeededBoardAsync(Page);
        var dialog = await OpenCardAsync(Page, "Move the blog to the new CMS");

        await dialog.GetByLabel("Clear due date").ClickAsync();
        await dialog.GetByTestId("card-dialog-save").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);

        await Page.ReloadAsync();
        await Expect(Card(Page, "Move the blog to the new CMS")).ToBeVisibleAsync();
        await Expect(Card(Page, "Move the blog to the new CMS").Locator(".due")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_label_name_that_is_in_use_is_refused_with_the_reason()
    {
        await OpenSeededBoardAsync(Page);
        var dialog = await OpenCardAsync(Page, "Write the redirect map");

        await Button(dialog, "Add a label").ClickAsync();
        await dialog.Locator(".new-label input").FillAsync("design");
        await Button(dialog, "Create label").ClickAsync();

        await Expect(dialog.GetByRole(AriaRole.Alert)).ToContainTextAsync("already has a label with this name");
    }

    [Fact]
    public async Task A_card_that_someone_else_changed_is_not_overwritten()
    {
        await OpenSeededBoardAsync(Page);
        var bobs = await NewPageAsync();
        await OpenSeededBoardAsync(bobs, Bob);
        var alice = await OpenCardAsync(Page, "Design the pricing page");
        var bob = await OpenCardAsync(bobs, "Design the pricing page");

        await bob.GetByTestId("card-dialog-title").Locator("input").FillAsync("Bob's title");
        await bob.GetByTestId("card-dialog-save").ClickAsync();
        await Expect(bob).ToHaveCountAsync(0);

        var title = alice.GetByTestId("card-dialog-title").Locator("input");
        await title.FillAsync("Alice's title");
        await alice.GetByTestId("card-dialog-save").ClickAsync();

        await Expect(alice.GetByRole(AriaRole.Alert)).ToContainTextAsync("Someone else changed this card");
        await Expect(title).ToHaveValueAsync("Alice's title");
        await Button(alice, "Reload").ClickAsync();
        await Expect(title).ToHaveValueAsync("Bob's title");
    }

    [Fact]
    public async Task A_removed_card_can_be_restored_from_the_archive()
    {
        await OpenSeededBoardAsync(Page);
        var dialog = await OpenCardAsync(Page, "Write the redirect map");

        await dialog.GetByTestId("card-dialog-remove").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(Card(Page, "Write the redirect map")).ToHaveCountAsync(0);
        // The card is gone, so the focus goes to its list.
        await Expect(List(Page, "Backlog").GetByTestId("card-add")).ToBeFocusedAsync();

        await Page.GetByLabel("Board actions").ClickAsync();
        await ChooseFromMenuAsync(Page, "Archived cards");
        await Page.GetByLabel("Restore Write the redirect map").ClickAsync();
        await Expect(Page.Locator("fluent-dialog")).ToContainTextAsync("No cards have been removed");
        // The button that was clicked is gone.
        await Expect(Page.Locator("fluent-dialog").GetByLabel("Close")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Escape");

        await ExpectCardsAsync(
            Page, "Backlog", "Choose an analytics tool", "Collect customer quotes", "Write the redirect map");
    }

    [Fact]
    public async Task The_user_can_leave_while_a_card_is_still_loading()
    {
        await OpenSeededBoardAsync(Page);
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/cards/*", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        await Card(Page, "Write the redirect map").ClickAsync();
        await Expect(Page.GetByTestId("card-dialog")).ToBeVisibleAsync();

        await Page.GoBackAsync();

        await Expect(Page.GetByTestId("board-create")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("card-dialog")).ToHaveCountAsync(0);
        release.SetResult();
    }

    [Fact]
    public async Task Escape_in_the_name_of_a_label_leaves_the_labels_open()
    {
        await OpenSeededBoardAsync(Page);
        var dialog = await OpenCardAsync(Page, "Write the redirect map");
        await Button(dialog, "Add a label").ClickAsync();
        await dialog.GetByLabel("Rename label Design").ClickAsync();
        var name = dialog.Locator(".picker li input[type=text]");
        await Expect(name).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Escape");

        await Expect(name).ToHaveCountAsync(0);
        await Expect(dialog.GetByLabel("Rename label Design")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task The_archive_can_be_closed_while_a_card_is_being_restored()
    {
        await OpenSeededBoardAsync(Page);
        var dialog = await OpenCardAsync(Page, "Write the redirect map");
        await dialog.GetByTestId("card-dialog-remove").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/restore", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        await Page.GetByLabel("Board actions").ClickAsync();
        await ChooseFromMenuAsync(Page, "Archived cards");
        await Page.GetByLabel("Restore Write the redirect map").ClickAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Page.Locator("fluent-dialog")).ToHaveCountAsync(0);

        await Page.RunAndWaitForResponseAsync(
            () =>
            {
                release.SetResult();
                return Task.CompletedTask;
            },
            response => response.Url.EndsWith("/restore"));

        // An unhandled error fails the test when it ends.
        await Page.WaitForTimeoutAsync(1000);
    }
}

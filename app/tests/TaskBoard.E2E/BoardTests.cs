namespace TaskBoard.E2E;

[Collection(BrowserCollection.Name)]
public sealed class BoardTests(Browser browser)
{
    [Fact]
    public async Task The_seeded_board_shows_labels_due_dates_progress_and_people()
    {
        var page = await browser.SignedInAsync(AppPage.Alice);
        await page.GetByTestId("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();

        await Expect(page.GetByTestId("list")).ToHaveCountAsync(4);
        await Expect(page.GetByTestId("card")).ToHaveCountAsync(8);

        var blog = page.Card("Move the blog to the new CMS");
        await Expect(blog).ToContainTextAsync("Development");
        await Expect(blog).ToContainTextAsync("Content");
        await Expect(blog).ToContainTextAsync("overdue");
        await Expect(blog).ToContainTextAsync("6 of 9");
        await Expect(blog.GetByRole(AriaRole.Img, new() { Name = "Alice Berg" })).ToBeVisibleAsync();
        await Expect(blog.GetByRole(AriaRole.Img, new() { Name = "Bob Lind" })).ToBeVisibleAsync();
        await Expect(page.GetByTestId("card").Filter(new() { HasText = "overdue" })).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task Cards_are_filtered_by_text_and_by_label()
    {
        var page = await browser.SignedInAsync(AppPage.Alice);
        await page.GetByTestId("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await Expect(page.GetByTestId("card")).ToHaveCountAsync(8);
        var filter = page.GetByTestId("filter-text").Locator("input");

        await filter.FillAsync("BLOG");
        await Expect(page.GetByTestId("card")).ToHaveCountAsync(1);
        await filter.FillAsync("");
        await Expect(page.GetByTestId("card")).ToHaveCountAsync(8);

        var research = page.Locator("fluent-toggle-button", new() { HasText = "Research" });
        await research.ClickAsync();
        await Expect(page.GetByTestId("card")).ToHaveCountAsync(2);

        // Several labels show the cards that have any of them; text narrows that down further.
        await page.Locator("fluent-toggle-button", new() { HasText = "Marketing" }).ClickAsync();
        await Expect(page.GetByTestId("card")).ToHaveCountAsync(3);
        await filter.FillAsync("audit");
        await Expect(page.GetByTestId("card")).ToHaveCountAsync(1);

        await filter.FillAsync("");
        await research.ClickAsync();
        await page.Locator("fluent-toggle-button", new() { HasText = "Marketing" }).ClickAsync();
        await Expect(page.GetByTestId("card")).ToHaveCountAsync(8);
    }

    [Fact]
    public async Task Lists_and_cards_can_be_arranged_and_stay_that_way()
    {
        var page = await browser.SignedInAsync(AppPage.Alice);
        await page.CreateBoardAsync();
        await page.AddListAsync("To do");
        await page.AddListAsync("Doing");
        await page.AddCardAsync("To do", "one");
        await page.AddCardAsync("To do", "two");
        await page.AddCardAsync("To do", "three");

        // Drag within a list: upwards, then downwards.
        await page.Card("three").DragToAsync(page.Card("one"));
        await page.ExpectCardsAsync("To do", "three", "one", "two");
        await page.Card("three").DragToAsync(page.Card("two"));
        await page.ExpectCardsAsync("To do", "one", "two", "three");

        // Drag between lists: onto the list, then in front of a card.
        await page.Card("one").DragToAsync(page.List("Doing"));
        await page.ExpectCardsAsync("Doing", "one");
        await page.Card("three").DragToAsync(page.Card("one"));
        await page.ExpectCardsAsync("Doing", "three", "one");

        // The same without a mouse.
        var move = page.Locator("[aria-label=\"Move card two\"]");
        await move.FocusAsync();
        await move.PressAsync("Enter");
        await page.GetByRole(AriaRole.Menuitem, new() { Name = "Move to Doing" }).PressAsync("Enter");
        await page.ExpectCardsAsync("Doing", "three", "one", "two");
        await Expect(move).ToBeFocusedAsync();
        await move.PressAsync("Enter");
        await page.GetByRole(AriaRole.Menuitem, new() { Name = "Move up" }).PressAsync("Enter");
        await page.ExpectCardsAsync("Doing", "three", "two", "one");

        // Reorder and rename lists.
        await page.Locator("[aria-label=\"Actions for list Doing\"]").ClickAsync();
        await page.List("Doing").GetByRole(AriaRole.Menuitem, new() { Name = "Move left" }).ClickAsync();
        await Expect(page.GetByTestId("list").First).ToHaveAttributeAsync("data-list-name", "Doing");
        await page.Locator("[aria-label=\"Actions for list To do\"]").ClickAsync();
        await page.List("To do").GetByRole(AriaRole.Menuitem, new() { Name = "Rename list" }).ClickAsync();
        await page.GetByRole(AriaRole.Textbox, new() { Name = "List name" }).FillAsync("Later");
        await page.Button("Rename").ClickAsync();
        await Expect(page.List("Later")).ToBeVisibleAsync();

        await page.ReloadAsync();
        await Expect(page.GetByTestId("list").First).ToHaveAttributeAsync("data-list-name", "Doing");
        await Expect(page.GetByTestId("list").Nth(1)).ToHaveAttributeAsync("data-list-name", "Later");
        await page.ExpectCardsAsync("Doing", "three", "two", "one");

        await page.DeleteBoardAsync();
    }

    [Fact]
    public async Task The_card_dialog_edits_every_field()
    {
        var page = await browser.SignedInAsync(AppPage.Alice);
        await page.CreateBoardAsync();
        await page.AddListAsync("To do");
        await page.AddListAsync("Done");
        await page.AddCardAsync("To do", "Draft");

        // Cancel throws the changes away.
        var dialog = await page.OpenCardAsync("Draft");
        await dialog.GetByTestId("card-dialog-title").Locator("input").FillAsync("Not saved");
        await dialog.Button("Cancel").ClickAsync();
        await Expect(page.GetByTestId("card-dialog")).ToHaveCountAsync(0);
        await Expect(page.Card("Draft")).ToBeVisibleAsync();

        dialog = await page.OpenCardAsync("Draft");
        await dialog.GetByTestId("card-dialog-title").Locator("input").FillAsync("Release notes");
        await dialog.GetByTestId("card-dialog-description").Locator("textarea").FillAsync("What changed, in short.");
        await dialog.Locator("input[type=date]").FillAsync("2020-01-15");

        await dialog.Button("Add an item").ClickAsync();
        var item = dialog.GetByRole(AriaRole.Textbox, new() { Name = "New item" });
        await item.FillAsync("Collect changes");
        await item.PressAsync("Enter");
        await Expect(item).ToHaveValueAsync("");
        await item.FillAsync("Publish");   // Left in the field: Save must not lose it.
        await dialog.Locator("fluent-checkbox").First.ClickAsync();
        await Expect(dialog).ToContainTextAsync("1 of 1");

        await dialog.Button("Add a label").ClickAsync();
        await dialog.GetByRole(AriaRole.Textbox, new() { Name = "New label" }).FillAsync("Urgent");
        await dialog.Locator("fluent-radio").Nth(3).ClickAsync();
        await dialog.Button("Create label").ClickAsync();
        await dialog.Locator("[aria-label=\"Rename label Urgent\"]").ClickAsync();
        await dialog.GetByRole(AriaRole.Textbox, new() { Name = "Label name" }).FillAsync("Now");
        await dialog.Button("Rename").ClickAsync();
        await Expect(dialog.Locator(".chips .label-pink")).ToHaveTextAsync("Now");

        await dialog.Button("Assign a member").ClickAsync();
        await dialog.Locator("fluent-field").Filter(new() { HasText = "Alice Berg" }).Locator("fluent-checkbox").ClickAsync();

        await dialog.GetByTestId("card-dialog-list").ClickAsync();
        await page.GetByRole(AriaRole.Option, new() { Name = "Done" }).ClickAsync();
        await page.SaveCardAsync();

        await page.ReloadAsync();
        await page.ExpectCardsAsync("Done", "Release notes");
        var card = page.Card("Release notes");
        await Expect(card).ToContainTextAsync("Now");
        await Expect(card).ToContainTextAsync("15 Jan 2020 overdue");
        await Expect(card).ToContainTextAsync("1 of 2");
        await Expect(card.GetByRole(AriaRole.Img, new() { Name = "Alice Berg" })).ToBeVisibleAsync();

        dialog = await page.OpenCardAsync("Release notes");
        await Expect(dialog.GetByTestId("card-dialog-description").Locator("textarea"))
            .ToHaveValueAsync("What changed, in short.");
        await Expect(dialog.Locator("input[type=date]")).ToHaveValueAsync("2020-01-15");
        await Expect(dialog).ToContainTextAsync("Publish");

        // Saving without touching the list leaves the card where it is, and a due date can be cleared.
        await dialog.Locator("input[type=date]").FillAsync("");
        await page.SaveCardAsync();
        await page.ExpectCardsAsync("Done", "Release notes");
        await Expect(card).Not.ToContainTextAsync("overdue");
        dialog = await page.OpenCardAsync("Release notes");
        await Expect(dialog.Locator("input[type=date]")).ToHaveValueAsync("");

        await dialog.GetByTestId("card-dialog-remove").ClickAsync();
        await Expect(page.GetByTestId("card")).ToHaveCountAsync(0);
        await page.ReloadAsync();
        await Expect(page.GetByTestId("list")).ToHaveCountAsync(2);
        await Expect(page.GetByTestId("card")).ToHaveCountAsync(0);

        await page.DeleteBoardAsync();
    }
}

using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace TaskBoard.E2ETests;

/// <summary>What a member sees on a board and does with its cards.</summary>
public sealed class BoardTests(AppFixture app) : BrowserTest(app)
{
    [Fact]
    public async Task The_seeded_board_shows_labels_due_dates_progress_and_people()
    {
        await SignInAsync();
        await ById("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();

        var overdue = Card("Move the blog to the new CMS");
        await Assertions.Expect(overdue).ToContainTextAsync("Development");
        await Assertions.Expect(overdue).ToContainTextAsync("Content");
        await Assertions.Expect(overdue).ToContainTextAsync("overdue");
        await Assertions.Expect(overdue).ToContainTextAsync("6 of 9");
        await Assertions.Expect(overdue.GetByRole(AriaRole.Img, new() { Name = "Alice Berg" })).ToBeVisibleAsync();
        await Assertions.Expect(overdue.GetByRole(AriaRole.Img, new() { Name = "Bob Lind" })).ToBeVisibleAsync();
        await Assertions.Expect(Card("Design the pricing page")).Not.ToContainTextAsync("overdue");
        await Assertions.Expect(ById("list")).ToHaveCountAsync(4);
    }

    [Fact]
    public async Task The_card_dialog_edits_every_field_and_the_changes_survive_a_reload()
    {
        await NewBoardAsync(("To do", ["Plan"]), ("Doing", []));
        await OpenCardAsync("Plan");

        await Field("card-dialog-title").FillAsync("Plan the launch");
        await Field("card-dialog-description").FillAsync("Invite the press.");
        await ById("card-dialog-list").ClickAsync();
        await Page.Locator("fluent-option").Filter(new() { HasText = "Doing" }).ClickAsync();
        await TextBox("Due date").FillAsync("2020-05-04");

        await Button("Add an item").ClickAsync();
        await TextBox("New checklist item").FillAsync("Write the list");
        await TextBox("New checklist item").PressAsync("Enter");
        await Page.Locator("fluent-checkbox[aria-label=\"Write the list\"]").ClickAsync();
        // Typed but not added: saving the card keeps it.
        await TextBox("New checklist item").FillAsync("Send it");

        await Button("Add a label").ClickAsync();
        await TextBox("New label").FillAsync("Urgent");
        await Page.Locator("fluent-radio[value=Pink]").ClickAsync();
        await Button("Create label").ClickAsync();
        await IconButton("Rename the label Urgent").ClickAsync();
        await TextBox("New name of the label Urgent").FillAsync("This week");
        await TextBox("New name of the label Urgent").PressAsync("Enter");
        await IconButton("Rename the label This week").WaitForAsync();
        await Button("Add a label").ClickAsync();

        await Button("Assign a member").ClickAsync();
        await Page.Locator("fluent-field:visible").Filter(new() { HasText = "Alice Berg" }).Locator("fluent-checkbox").ClickAsync();
        await Button("Assign a member").ClickAsync();

        await SaveCardAsync();
        await ExpectCardsAsync("Doing", "Plan the launch");
        await Page.ReloadAsync();

        var card = List("Doing").Locator("[data-card-title=\"Plan the launch\"]");
        await Assertions.Expect(card).ToContainTextAsync("This week");
        await Assertions.Expect(card).ToContainTextAsync("4 May 2020 overdue");
        await Assertions.Expect(card).ToContainTextAsync("1 of 2");
        await Assertions.Expect(card.GetByRole(AriaRole.Img, new() { Name = "Alice Berg" })).ToBeVisibleAsync();
        await OpenCardAsync("Plan the launch");
        await Assertions.Expect(Field("card-dialog-title")).ToHaveValueAsync("Plan the launch");
        await Assertions.Expect(Field("card-dialog-description")).ToHaveValueAsync("Invite the press.");
        await Assertions.Expect(TextBox("Due date")).ToHaveValueAsync("2020-05-04");
    }

    [Fact]
    public async Task Cancel_and_Escape_discard_the_changes()
    {
        await NewBoardAsync(("To do", ["Keep"]));

        await OpenCardAsync("Keep");
        await Field("card-dialog-title").FillAsync("Cancelled");
        await Button("Cancel").ClickAsync();
        await Assertions.Expect(ById("card-dialog")).ToHaveCountAsync(0);

        await OpenCardAsync("Keep");
        await Field("card-dialog-title").FillAsync("Escaped");
        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(ById("card-dialog")).ToHaveCountAsync(0);

        await ExpectCardsAsync("To do", "Keep");
    }

    [Fact]
    public async Task A_save_over_a_newer_change_is_refused_and_the_newer_card_can_be_shown()
    {
        await NewBoardAsync(("To do", ["Shared"]));
        await OpenCardAsync("Shared");

        // A second window saves the same card first.
        var second = await Page.Context.NewPageAsync();
        await second.GotoAsync(Page.Url);
        await second.GetByTestId("card").ClickAsync();
        await second.GetByTestId("card-dialog-title").Locator("input").FillAsync("Theirs");
        await second.GetByTestId("card-dialog-save").ClickAsync();
        await Assertions.Expect(second.GetByTestId("card-dialog")).ToHaveCountAsync(0);

        await Field("card-dialog-title").FillAsync("Mine");
        await ById("card-dialog-save").ClickAsync();
        await Assertions.Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Someone else changed this card");
        await Button("Discard mine and show theirs").ClickAsync();

        await Assertions.Expect(Field("card-dialog-title")).ToHaveValueAsync("Theirs");
    }

    [Fact]
    public async Task Escape_in_the_open_list_dropdown_closes_the_list_and_keeps_the_card_open()
    {
        await NewBoardAsync(("To do", ["a"]), ("Done", []));
        await OpenCardAsync("a");
        await Field("card-dialog-title").FillAsync("Not yet saved");
        await ById("card-dialog-list").ClickAsync();
        var option = Page.Locator("fluent-option").Filter(new() { HasText = "Done" });
        await Assertions.Expect(option).ToBeVisibleAsync();

        await Page.Keyboard.PressAsync("Escape");

        await Assertions.Expect(option).ToBeHiddenAsync();
        await Assertions.Expect(Field("card-dialog-title")).ToHaveValueAsync("Not yet saved");
        // With the list closed, Escape closes the dialog as before.
        await Page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(ById("card-dialog")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Remove_takes_the_card_off_the_board()
    {
        await NewBoardAsync(("To do", ["Stay", "Go"]));

        await OpenCardAsync("Go");
        await ById("card-dialog-remove").ClickAsync();

        await ExpectCardsAsync("To do", "Stay");
        await Page.ReloadAsync();
        await ExpectCardsAsync("To do", "Stay");
    }

    [Fact]
    public async Task The_filter_shows_cards_by_text_and_by_label()
    {
        await NewBoardAsync(("To do", ["Alpha", "Beta"]));
        await OpenCardAsync("Alpha");
        await Field("card-dialog-description").FillAsync("About zebras");
        await Button("Add a label").ClickAsync();
        await TextBox("New label").FillAsync("Marked");
        await Button("Create label").ClickAsync();
        await IconButton("Rename the label Marked").WaitForAsync();
        await Button("Add a label").ClickAsync();
        await SaveCardAsync();

        await Field("filter-text").FillAsync("BET");
        await ExpectCardsAsync("To do", "Beta");
        await Field("filter-text").FillAsync("zebra");
        await ExpectCardsAsync("To do", "Alpha");
        await Field("filter-text").FillAsync("");
        await ExpectCardsAsync("To do", "Alpha", "Beta");

        var label = Page.GetByRole(AriaRole.Group, new() { Name = "Filter by label" }).Locator("fluent-toggle-button").Filter(new() { HasText = "Marked" });
        await label.ClickAsync();
        await ExpectCardsAsync("To do", "Alpha");
        await Assertions.Expect(label).ToHaveAttributeAsync("pressed", new Regex(".*"));
        await label.ClickAsync();
        await ExpectCardsAsync("To do", "Alpha", "Beta");
    }
}

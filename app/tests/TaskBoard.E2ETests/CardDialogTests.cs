using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2ETests;

public class CardDialogTests(RunningApp app) : BrowserTest(app)
{
    private ILocator Button(string name) => Id("card-dialog").Locator("fluent-button", new() { HasText = name });

    private ILocator Option(string name) => Id("card-dialog").Locator(".picker").GetByLabel(name, new() { Exact = true });

    private ILocator Items => Id("card-dialog").Locator(".checklist li");

    // Typed key by key: the box must be empty and ready again after each item.
    private async Task AddItemAsync(string text)
    {
        var input = Id("card-dialog").GetByLabel("New checklist item").Locator("input");
        await Expect(input).ToHaveValueAsync("");
        await input.PressSequentiallyAsync(text);
        await input.PressAsync("Enter");
    }

    [Fact]
    public async Task Every_field_can_be_edited_and_is_still_there_after_a_reload()
    {
        await NewBoardAsync(("To do", ["Draft"]), ("Done", []));
        await OpenCardAsync("Draft");

        await Input("card-dialog-title").FillAsync("Final");
        await Input("card-dialog-description").FillAsync("What it is about");
        await Input("card-dialog-due").FillAsync("2020-03-04");
        await PickListAsync("Done");

        await Button("Add an item").ClickAsync();
        await AddItemAsync("Write");
        await AddItemAsync("Check");
        await AddItemAsync("Drop me");
        await Expect(Items).ToHaveCountAsync(3);
        await Items.Filter(new() { HasText = "Write" }).Locator("fluent-checkbox").ClickAsync();
        await Id("card-dialog").GetByLabel("Remove item Drop me").ClickAsync();
        await Expect(Id("card-dialog")).ToContainTextAsync("1 of 2");

        await Button("Add a label").ClickAsync();
        await Id("card-dialog").GetByLabel("New label name").Locator("input").FillAsync("Urgent");
        await Button("Create label").ClickAsync();
        await Expect(Id("card-dialog").Locator(".chips .label-chip")).ToHaveTextAsync(["Urgent"]);

        await Button("Assign a member").ClickAsync();
        await Option("Alice Berg").ClickAsync();

        await SaveCardAsync();
        await Page.ReloadAsync();

        var card = Card("Final");
        await Expect(TitlesIn("Done")).ToHaveTextAsync(["Final"]);
        await Expect(card.Locator(".label-chip")).ToHaveTextAsync(["Urgent"]);
        await Expect(card.Locator(".card-due.overdue")).ToContainTextAsync("4 Mar 2020");
        await Expect(card).ToContainTextAsync("1 of 2");
        await Expect(card.GetByRole(AriaRole.Img, new() { Name = "Alice Berg" })).ToBeVisibleAsync();

        await OpenCardAsync("Final");
        await Expect(Input("card-dialog-description")).ToHaveValueAsync("What it is about");
        await Expect(Input("card-dialog-due")).ToHaveValueAsync("2020-03-04");
        await Expect(Id("card-dialog-list")).ToContainTextAsync("Done");
        await Expect(Items).ToHaveTextAsync([Exactly("Write"), Exactly("Check")]);
        await Expect(Items.First).ToHaveClassAsync("done");
    }

    [Fact]
    public async Task Cancel_and_Escape_discard_what_was_typed()
    {
        await NewBoardAsync(("To do", ["Keep"]));

        await OpenCardAsync("Keep");
        await Input("card-dialog-title").FillAsync("Changed");
        await Button("Cancel").ClickAsync();
        await Expect(Id("card-dialog")).ToHaveCountAsync(0);

        await OpenCardAsync("Keep");
        await Input("card-dialog-description").FillAsync("Changed");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Id("card-dialog")).ToHaveCountAsync(0);

        await OpenCardAsync("Keep");
        await Expect(Input("card-dialog-description")).ToHaveValueAsync("");
    }

    [Fact]
    public async Task Save_keeps_a_card_in_place_and_refuses_an_empty_title()
    {
        await NewBoardAsync(("To do", ["One", "Two"]));
        await OpenCardAsync("One");

        await Input("card-dialog-title").FillAsync("");
        await Id("card-dialog-save").ClickAsync();
        await Expect(Id("card-dialog")).ToContainTextAsync("A card needs a title");

        await Input("card-dialog-title").FillAsync("First");
        await SaveCardAsync();
        await Expect(TitlesIn("To do")).ToHaveTextAsync(["First", "Two"]);
    }

    [Fact]
    public async Task A_removed_card_is_gone_from_the_board()
    {
        await NewBoardAsync(("To do", ["Stay", "Go"]));
        await OpenCardAsync("Go");

        await Id("card-dialog-remove").ClickAsync();

        await Expect(Id("card-dialog")).ToHaveCountAsync(0);
        await Expect(Card("Go")).ToHaveCountAsync(0);
        await Page.ReloadAsync();
        await Expect(TitlesIn("To do")).ToHaveTextAsync(["Stay"]);
    }
}

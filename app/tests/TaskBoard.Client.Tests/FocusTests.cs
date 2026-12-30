using AngleSharp.Dom;
using Bunit;
using TaskBoard.Shared;
using static TaskBoard.Client.Tests.SampleBoard;

namespace TaskBoard.Client.Tests;

/// <summary>What a keyboard user is on must not vanish under them: the focus goes back to where they came from.</summary>
public class FocusTests : BoardScreenTest
{
    private static IElement In(IRenderedComponent<App> app, string list, string testId) =>
        List(app, list).QuerySelector(TestId(testId))!;

    [Fact]
    public void After_a_card_is_added_or_given_up_the_focus_is_on_add_a_card_of_that_list()
    {
        Api.On($"POST {BoardUrl}/lists/{Done}/cards");
        var app = OpenBoard();
        Assert.Null(Focused);

        In(app, "Done", "card-add").Click();
        Type(app, "card-title-input", "Ship it");
        Submit(app, "card-add-submit");

        app.WaitForAssertion(() => Assert.False(Has(app, "card-title-input")));
        HasFocus(app, () => In(app, "Done", "card-add"));

        In(app, "To do", "card-add").Click();
        Click(app, "form-cancel");

        HasFocus(app, () => In(app, "To do", "card-add"));
    }

    [Fact]
    public void After_the_list_form_closes_the_focus_is_on_add_a_list()
    {
        var app = OpenBoard();
        Click(app, "list-add");

        Element(app, "list-add-submit").Closest("form")!.KeyDown("Escape");

        HasFocus(app, () => Element(app, "list-add"));
    }

    [Fact]
    public async Task After_a_list_is_renamed_or_moved_the_focus_is_on_its_menu_button()
    {
        Api.On($"PUT {BoardUrl}/lists/{Done}");
        Api.On($"POST {BoardUrl}/lists/{Done}/move");
        var app = OpenBoard();

        await Choose(app, "Done", "list-rename");
        Submit(app, "list-rename-submit");

        app.WaitForAssertion(() => Assert.False(Has(app, "list-rename-input")));
        HasFocus(app, () => In(app, "Done", "list-menu"));

        var board = Board();
        Api.On($"GET {BoardUrl}", board with { Lists = [board.Lists[1], board.Lists[0]] });
        await Choose(app, "Done", "list-left");

        HasFocus(app, () => In(app, "Done", "list-menu"));
    }

    // Otherwise a later change by someone else would pull the focus away from what is being typed.
    [Fact]
    public async Task The_menu_button_takes_the_focus_only_once()
    {
        Api.On($"PUT {BoardUrl}/lists/{Done}");
        Api.On($"POST {BoardUrl}/lists");
        var app = OpenBoard();
        await Choose(app, "Done", "list-rename");
        Submit(app, "list-rename-submit");
        HasFocus(app, () => In(app, "Done", "list-menu"));
        var menu = In(app, "Done", "list-menu").Id;

        var board = Board();
        Api.On($"GET {BoardUrl}", board with { Lists = [board.Lists[1], board.Lists[0]] });
        Click(app, "list-add");
        Type(app, "list-name-input", "Later");
        Submit(app, "list-add-submit");

        HasFocus(app, () => Element(app, "list-add"));
        Assert.Single(JSInterop.Invocations, i => i.Arguments.Count > 0 && i.Arguments[0] is string id && id.StartsWith(menu![..^2]));
    }

    [Fact]
    public void After_an_item_or_a_label_is_renamed_the_focus_is_back_on_it()
    {
        Api.On($"GET {BoardUrl}/cards/{Pricing}", new CardDto(
            Pricing, Todo, "Design the pricing page", "", null, [], [], [new(Guid.NewGuid(), "Compare layouts", false)], 1));
        Api.On($"PUT {BoardUrl}/labels/{Design.Id}");
        var app = OpenBoard();
        CardTile(app, "Design the pricing page").Click();
        Click(app, "item-text");

        Element(app, "item-rename").ParentElement!.KeyDown("Enter");

        HasFocus(app, () => Element(app, "item-text"));

        Click(app, "label-picker");
        IElement Rename() => app.Find("[aria-label='Rename label Design']");
        Rename().Click();
        Submit(app, "label-rename-submit");

        HasFocus(app, Rename);
    }

    [Theory]
    [InlineData("members", "members-close")]
    [InlineData("archive-open", "archive-close")]
    [InlineData("board-delete", "board-delete-cancel")]
    public void A_dialog_closed_by_its_button_gives_the_focus_back(string open, string close)
    {
        Api.On($"GET {BoardUrl}/archive", Array.Empty<ArchivedCardDto>());
        var app = OpenBoard();
        Click(app, open);
        app.WaitForElement(TestId(close));

        Click(app, close);

        app.WaitForAssertion(() => Assert.False(Has(app, close)));
        Assert.True(HidDialog);
    }
}

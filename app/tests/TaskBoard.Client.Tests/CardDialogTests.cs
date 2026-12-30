using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Shared;
using static TaskBoard.Client.Tests.SampleBoard;

namespace TaskBoard.Client.Tests;

public class CardDialogTests : BoardScreenTest
{
    private static readonly string CardUrl = $"{BoardUrl}/cards/{Pricing}";

    private static readonly ChecklistItemDto Compare = new(Guid.NewGuid(), "Compare layouts", true);
    private static readonly ChecklistItemDto Review = new(Guid.NewGuid(), "Review with sales", false);

    private static readonly CardDto Card = new(
        Pricing, Todo, "Design the pricing page", "Yearly price first.\nTable below.", new DateOnly(2026, 12, 30),
        [Design.Id], [SampleBoard.Alice.Id], [Compare, Review], 4);

    public CardDialogTests() => Api.On($"GET {CardUrl}", Card);

    private IRenderedComponent<App> OpenCard()
    {
        var app = OpenBoard();
        CardTile(app, "Design the pricing page").Click();
        app.WaitForElement(TestId("card-dialog-title"));
        return app;
    }

    private SaveCardRequest Saved() => Assert.Single(Api.Sent<SaveCardRequest>($"PUT {CardUrl}"));

    private static List<string> Items(IRenderedComponent<App> app) =>
        [.. app.FindAll(TestId("item")).Select(i => (i.QuerySelector(".done") is null ? "- " : "x ") + i.TextContent.Trim().TrimEnd('×').Trim())];

    [Fact]
    public void Enter_on_a_card_opens_the_dialog_with_the_card_as_it_is_now()
    {
        Api.On($"GET {CardUrl}", Card with { Title = "Renamed by Bob" });
        var app = OpenBoard();

        CardTile(app, "Design the pricing page").KeyDown("Enter");

        Assert.Equal("Renamed by Bob", Value(Element(app, "card-dialog-title")));
        Assert.Equal("Yearly price first.\nTable below.", Value(Element(app, "card-dialog-description")));
        Assert.Equal(["x Compare layouts", "- Review with sales"], Items(app));
        Assert.Contains("1 of 2", Element(app, "card-dialog").TextContent);
        Assert.Contains("Alice Berg", Element(app, "card-dialog").TextContent);
    }

    [Fact]
    public void A_card_that_cannot_be_loaded_shows_a_message_and_retry()
    {
        Api.Unreachable($"GET {CardUrl}");
        var app = OpenBoard();
        CardTile(app, "Design the pricing page").Click();
        SeesText(app, "The server cannot be reached.");

        Api.On($"GET {CardUrl}", Card);
        Click(app, "retry");

        app.WaitForElement(TestId("card-dialog-title"));
    }

    [Fact]
    public void A_card_that_someone_else_removed_says_so_and_leaves_the_board()
    {
        Api.Refuse($"GET {CardUrl}", HttpStatusCode.Conflict, "This card was removed");
        var app = OpenBoard();
        Api.On($"GET {BoardUrl}", Board() with { Lists = [Board().Lists[0] with { Cards = [BlogCard] }, Board().Lists[1]] });

        CardTile(app, "Design the pricing page").Click();

        SeesText(app, "This card was removed");
        app.WaitForAssertion(() => Assert.Empty(app.FindAll("[data-card-title='Design the pricing page']")));
    }

    [Fact]
    public async Task Save_sends_every_field_and_closes_the_dialog()
    {
        Api.On($"PUT {CardUrl}");
        var app = OpenCard();

        Type(app, "card-dialog-title", "Price page");
        Type(app, "card-dialog-description", "New text");
        var list = app.FindComponent<FluentSelect<ListDto, Guid>>();
        await list.InvokeAsync(() => list.Instance.ValueChanged.InvokeAsync(Done));
        var due = app.FindComponent<FluentDatePicker<DateOnly?>>();
        await due.InvokeAsync(() => due.Instance.ValueChanged.InvokeAsync(new DateOnly(2027, 1, 5)));
        Click(app, "card-dialog-save");

        app.WaitForAssertion(() => Assert.False(Has(app, "card-dialog")));
        var sent = Saved();
        Assert.Equal((4, Done, "Price page", "New text", new DateOnly(2027, 1, 5)),
            (sent.Version, sent.ListId, sent.Title, sent.Description, sent.DueDate!.Value));
        Assert.Equal([Design.Id], sent.LabelIds);
        Assert.Equal([SampleBoard.Alice.Id], sent.AssigneeIds);
        Assert.Equal([Compare, Review], sent.Checklist);
        Assert.Equal(2, Api.Count($"GET {BoardUrl}"));
    }

    [Fact]
    public void A_due_date_can_be_cleared()
    {
        Api.On($"PUT {CardUrl}");
        var app = OpenCard();

        Click(app, "due-clear");
        Click(app, "card-dialog-save");

        app.WaitForAssertion(() => Assert.Null(Saved().DueDate));
    }

    [Fact]
    public void A_due_date_that_is_no_date_is_not_silently_replaced_by_the_old_one()
    {
        Api.On($"PUT {CardUrl}");
        var app = OpenCard();

        Type(app, "card-dialog-due", "99/99/2027");
        Click(app, "card-dialog-save");

        SeesText(app, "The due date is not a date.");
        Assert.Equal(0, Api.Count($"PUT {CardUrl}"));
        Assert.Equal("99/99/2027", Value(Element(app, "card-dialog-due")));
        Type(app, "card-dialog-due", "05/01/2027");
        Click(app, "card-dialog-save");
        app.WaitForAssertion(() => Assert.Equal(new DateOnly(2027, 1, 5), Saved().DueDate));
    }

    [Fact]
    public void Checklist_items_are_added_ticked_renamed_and_removed()
    {
        Api.On($"PUT {CardUrl}");
        var app = OpenCard();
        var item = app.FindComponents<FluentCheckbox>()[1];

        item.InvokeAsync(() => item.Instance.ValueChanged.InvokeAsync(true));
        app.FindAll(TestId("item-text"))[1].Click();
        Type(app, "item-rename", "Review with support");
        Element(app, "item-rename").KeyDown("Enter");
        app.FindAll(TestId("item-remove"))[0].Click();
        Click(app, "item-add");
        Type(app, "item-new", "Ship it");
        Element(app, "item-new").KeyDown("Enter");

        Assert.Equal(["x Review with support", "- Ship it"], Items(app));
        Assert.Contains("1 of 2", Element(app, "card-dialog").TextContent);
        Click(app, "card-dialog-save");
        app.WaitForAssertion(() => Assert.Equal(
            [Review with { Text = "Review with support", Done = true }, new ChecklistItemDto(null, "Ship it", false)],
            Saved().Checklist));
    }

    [Fact]
    public void An_item_that_is_typed_but_not_yet_added_is_saved_too()
    {
        Api.On($"PUT {CardUrl}");
        var app = OpenCard();

        Click(app, "item-add");
        Type(app, "item-new", "Half way there");
        Click(app, "card-dialog-save");

        app.WaitForAssertion(() => Assert.Equal("Half way there", Saved().Checklist[^1].Text));
    }

    [Fact]
    public void Labels_and_assignees_are_put_on_and_taken_off()
    {
        Api.On($"PUT {CardUrl}");
        var app = OpenCard();

        Click(app, "label-picker");
        Pick(app, "label-choice", Design.Name);
        Pick(app, "label-choice", Content.Name);
        Click(app, "member-picker");
        Pick(app, "member-choice", SampleBoard.Bob.Name);
        Click(app, "card-dialog-save");

        app.WaitForAssertion(() => Assert.Equal([Content.Id], Saved().LabelIds));
        Assert.Equal([SampleBoard.Alice.Id, SampleBoard.Bob.Id], Saved().AssigneeIds);
    }

    // The dialog no longer lists someone who is no member, so there is nothing to untick.
    [Fact]
    public void Someone_picked_who_was_removed_from_the_board_meanwhile_does_not_block_saving()
    {
        Api.Refuse($"PUT {CardUrl}", HttpStatusCode.BadRequest, "Only members of the board can be assigned.");
        var app = OpenCard();
        Click(app, "member-picker");
        Pick(app, "member-choice", "Bob Lind");
        Api.On($"GET {BoardUrl}", Board() with { Members = [Board().Members[0]] });
        Click(app, "card-dialog-save");
        SeesText(app, "Only members of the board can be assigned.");
        Api.On($"PUT {CardUrl}");

        Click(app, "card-dialog-save");

        app.WaitForAssertion(() => Assert.False(Has(app, "card-dialog")));
        Assert.Equal([SampleBoard.Alice.Id], Api.Sent<SaveCardRequest>($"PUT {CardUrl}")[^1].AssigneeIds);
    }

    private static void Pick(IRenderedComponent<App> app, string testId, string name)
    {
        var box = app.FindComponents<FluentCheckbox>().Single(c =>
            c.Instance.AdditionalAttributes?.GetValueOrDefault("data-testid") as string == testId && c.Instance.Label == name);
        box.InvokeAsync(() => box.Instance.ValueChanged.InvokeAsync(!box.Instance.Value));
    }

    [Fact]
    public void A_new_label_is_stored_at_once_and_put_on_the_card()
    {
        var urgent = new LabelDto(Guid.NewGuid(), "Urgent", LabelColor.Purple);
        Api.On($"POST {BoardUrl}/labels", urgent);
        Api.On($"PUT {CardUrl}");
        var app = OpenCard();

        Click(app, "label-picker");
        Type(app, "label-name", "Urgent");
        Api.On($"GET {BoardUrl}", Board() with { Labels = [.. Board().Labels, urgent] });
        Submit(app, "label-create");

        app.WaitForAssertion(() => Assert.Contains("Urgent", Element(app, "card-labels").TextContent));
        Assert.Equal(new CreateLabelRequest("Urgent", LabelColor.Purple), Assert.Single(Api.Sent<CreateLabelRequest>($"POST {BoardUrl}/labels")));
        Assert.Equal(0, Api.Count($"PUT {CardUrl}"));
        Click(app, "card-dialog-save");
        app.WaitForAssertion(() => Assert.Equal([Design.Id, urgent.Id], Saved().LabelIds));
    }

    [Fact]
    public void A_label_is_renamed_at_once_and_a_taken_name_stays_typed()
    {
        Api.Refuse($"PUT {BoardUrl}/labels/{Design.Id}", HttpStatusCode.Conflict, "This board already has a label called “Content”.");
        var app = OpenCard();

        Click(app, "label-picker");
        app.FindAll(TestId("label-rename")).Single(b => b.GetAttribute("aria-label") == "Rename label Design").Click();
        Type(app, "label-rename-input", "Content");
        Submit(app, "label-rename-submit");

        SeesText(app, "already has a label");
        Assert.Equal("Content", Value(Element(app, "label-rename-input")));
    }

    [Fact]
    public void While_a_label_is_stored_the_dialog_can_be_neither_closed_nor_saved()
    {
        Api.Hold($"POST {BoardUrl}/labels");
        var app = OpenCard();
        Click(app, "label-picker");
        Type(app, "label-name", "Urgent");

        Submit(app, "label-create");

        app.WaitForAssertion(() => Assert.True(Element(app, "card-dialog-save").HasAttribute("disabled")));
        Assert.True(Element(app, "card-dialog-cancel").HasAttribute("disabled"));
        Assert.True(Element(app, "card-dialog-remove").HasAttribute("disabled"));
        Assert.True(app.FindComponents<FluentDialog>().Single().Instance.PreventDismissOnEscape);
    }

    [Fact]
    public void Cancel_discards_without_asking()
    {
        var app = OpenCard();
        Type(app, "card-dialog-title", "Never mind");

        Click(app, "card-dialog-cancel");

        app.WaitForAssertion(() => Assert.False(Has(app, "card-dialog")));
        Assert.Equal(0, Api.Count($"PUT {CardUrl}"));
    }

    [Fact]
    public void While_saving_the_dialog_takes_no_input_and_sends_nothing_twice()
    {
        Api.Hold($"PUT {CardUrl}");
        var app = OpenCard();

        Click(app, "card-dialog-save");
        Click(app, "card-dialog-save");

        app.WaitForAssertion(() => Assert.True(Element(app, "card-dialog").HasAttribute("inert")));
        foreach (var button in new[] { "card-dialog-save", "card-dialog-cancel", "card-dialog-remove" })
        {
            Assert.True(Element(app, button).HasAttribute("disabled"), button);
        }

        Assert.True(app.FindComponents<FluentDialog>().Single().Instance.PreventDismissOnEscape);
        Assert.Equal(1, Api.Count($"PUT {CardUrl}"));
    }

    [Fact]
    public void A_refused_save_keeps_the_typed_text_until_reload()
    {
        Api.Refuse($"PUT {CardUrl}", HttpStatusCode.Conflict, "Someone else has changed this card.", ErrorCodes.Stale);
        var app = OpenCard();
        Type(app, "card-dialog-title", "Mine");
        Api.On($"GET {CardUrl}", Card with { Title = "Theirs", Version = 5 });

        Click(app, "card-dialog-save");

        SeesText(app, "Someone else has changed this card.");
        Assert.Equal("Mine", Value(Element(app, "card-dialog-title")));
        Click(app, "reload");
        app.WaitForAssertion(() => Assert.Equal("Theirs", Value(Element(app, "card-dialog-title"))));
        Assert.DoesNotContain("Someone else has changed this card.", app.Markup);
    }

    // Whatever is typed while the current card is on its way would be replaced by it.
    [Fact]
    public void While_reloading_the_dialog_takes_no_input()
    {
        Api.Refuse($"PUT {CardUrl}", HttpStatusCode.Conflict, "Someone else has changed this card.", ErrorCodes.Stale);
        var app = OpenCard();
        Click(app, "card-dialog-save");
        app.WaitForElement(TestId("reload"));
        var release = Api.Hold($"GET {CardUrl}");

        Click(app, "reload");

        app.WaitForAssertion(() => Assert.True(Element(app, "card-dialog").HasAttribute("inert")));
        Assert.True(Element(app, "card-dialog-save").HasAttribute("disabled"));
        release(HttpStatusCode.OK, Card with { Title = "Theirs", Version = 5 });
        app.WaitForAssertion(() => Assert.Equal("Theirs", Value(Element(app, "card-dialog-title"))));
        Assert.False(Element(app, "card-dialog").HasAttribute("inert"));
    }

    [Fact]
    public void While_a_label_is_created_its_form_takes_no_input()
    {
        Api.Hold($"POST {BoardUrl}/labels");
        var app = OpenCard();
        Click(app, "label-picker");
        Type(app, "label-name", "Urgent");

        Submit(app, "label-create");

        app.WaitForAssertion(() => Assert.True(Element(app, "label-name").HasAttribute("readonly")));
        Assert.True(Element(app, "label-color").HasAttribute("disabled"));
    }

    [Fact]
    public void Text_stays_when_the_board_is_gone_by_the_time_of_saving()
    {
        Api.Refuse($"PUT {CardUrl}", HttpStatusCode.NotFound, "Board not found");
        var app = OpenCard();
        Type(app, "card-dialog-description", "A long thought");
        Api.Refuse($"GET {BoardUrl}", HttpStatusCode.NotFound, "Board not found");

        Click(app, "card-dialog-save");

        SeesText(app, "Board not found");
        Assert.Equal("A long thought", Value(Element(app, "card-dialog-description")));
    }

    [Fact]
    public void Remove_card_archives_at_once_without_asking()
    {
        Api.On($"DELETE {CardUrl}");
        var app = OpenCard();

        Click(app, "card-dialog-remove");

        app.WaitForAssertion(() => Assert.False(Has(app, "card-dialog")));
        Assert.Equal(1, Api.Count($"DELETE {CardUrl}"));
    }

    [Fact]
    public void An_ended_session_during_a_save_leads_to_the_sign_in_page()
    {
        Api.Refuse($"PUT {CardUrl}", HttpStatusCode.Unauthorized);
        var app = OpenCard();

        Click(app, "card-dialog-save");

        app.WaitForElement(TestId("login-submit"));
        Assert.False(Has(app, "card-dialog"));
    }
}

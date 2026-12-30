using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public class CardDialogTests : BoardTest
{
    private string SaveCall => Sample.Call("PUT", $"cards/{Sample.Pricing.Id}");

    private IRenderedComponent<BoardPage> OpenDialog()
    {
        var screen = Open();
        CardElement(screen, "Design the pricing page").Click();
        return screen;
    }

    private static bool DialogOpen(IRenderedComponent<BoardPage> screen) => screen.Has("[data-testid='card-dialog']");

    private static IElement Labelled(IRenderedComponent<BoardPage> screen, string label) => screen.Find($"[aria-label='{label}']");

    private static void Choose(IRenderedComponent<BoardPage> screen, string testId, string option)
    {
        var dropdown = screen.TestId(testId);
        var chosen = dropdown.QuerySelectorAll("fluent-option").Single(o => o.TextContent.Trim() == option);
        dropdown.TriggerEvent("ondropdownchange", new DropdownEventArgs { Id = dropdown.Id, SelectedOptions = chosen.Id });
    }

    private static IElement Tick(IRenderedComponent<BoardPage> screen, string name) =>
        screen.FindAll("fluent-checkbox").Single(c => c.GetAttribute("aria-label") == name);

    [Fact]
    public void The_dialog_shows_every_field_of_the_card()
    {
        var screen = OpenDialog();

        Assert.Equal("Design the pricing page", screen.TestId("card-dialog-title").GetAttribute("value"));
        Assert.Equal("Three plans side by side.", screen.TestId("card-dialog-description").GetAttribute("value"));
        Assert.Equal(["Backlog", "Done"], screen.TestId("card-dialog-list").QuerySelectorAll("fluent-option").Select(o => o.TextContent.Trim()));
        Assert.Equal("Backlog", screen.TestId("card-dialog-list").QuerySelector("fluent-option[selected]")!.TextContent.Trim());
        Assert.Equal(Sample.Today.AddDays(2).ToString("yyyy-MM-dd"), Labelled(screen, "Due date").GetAttribute("value"));
        var dialog = screen.TestId("card-dialog");
        Assert.Equal("Design", dialog.QuerySelector(".chosen-labels .label")!.TextContent.Trim());
        Assert.Equal("1 of 2", dialog.QuerySelector(".checklist-count")!.TextContent.Trim());
        Assert.Equal(("1", "2"), (dialog.QuerySelector("fluent-progress-bar")!.GetAttribute("value"), dialog.QuerySelector("fluent-progress-bar")!.GetAttribute("max")));
        Assert.Equal(["Compare layouts", "Review with sales"], dialog.QuerySelectorAll(".item-text").Select(i => i.TextContent.Trim()));
        Assert.Equal("Alice Berg", dialog.QuerySelector(".assigned li .name")!.TextContent.Trim());
    }

    [Fact]
    public void Enter_on_a_card_opens_it()
    {
        var screen = Open();

        CardElement(screen, "Move the blog").KeyDown("Enter");

        Assert.Equal("Move the blog", screen.TestId("card-dialog-title").GetAttribute("value"));
    }

    [Fact]
    public void Save_stores_what_was_edited_and_closes_and_the_card_gets_the_focus()
    {
        Server.Done(SaveCall);
        var screen = OpenDialog();
        screen.TestId("card-dialog-title").Change("Pricing");
        screen.TestId("card-dialog-description").Change("New text.");
        Choose(screen, "card-dialog-list", "Done");
        Labelled(screen, "Due date").Change("2030-01-31");
        Assert.Single(Server.Calls, Sample.Read);
        Assert.DoesNotContain(SaveCall, Server.Calls);

        screen.TestId("card-dialog-save").Click();

        screen.WaitForAssertion(() => Assert.False(DialogOpen(screen)));
        var sent = Server.Sent<UpdateCardRequest>(SaveCall);
        Assert.Equal(("Pricing", "New text.", Sample.Done.Id, (DateOnly?)new DateOnly(2030, 1, 31), 3), (sent.Title, sent.Description, sent.ListId, sent.DueDate, sent.Version));
        Assert.Equal([Sample.Design.Id], sent.LabelIds);
        Assert.Equal([Sample.Alice.Id], sent.AssigneeIds);
        Assert.Equal(Sample.Pricing.Checklist, sent.Checklist);
        Assert.Equal($"card-{Sample.Pricing.Id}", JSInterop.Invocations["taskBoard.focus"].Single().Arguments[0]);
    }

    [Fact]
    public void Cancel_and_Esc_close_without_saving()
    {
        var screen = OpenDialog();
        screen.TestId("card-dialog-title").Change("Changed");
        screen.Button("Cancel").Click();
        Assert.False(DialogOpen(screen));

        CardElement(screen, "Design the pricing page").Click();
        Assert.Equal("Design the pricing page", screen.TestId("card-dialog-title").GetAttribute("value"));
        // What the browser reports when Esc has closed the dialog.
        var dialog = screen.Find("fluent-dialog");
        dialog.TriggerEvent("ondialogtoggle", new DialogToggleEventArgs { Id = dialog.Id, Type = "toggle", OldState = "open", NewState = "closed" });

        Assert.False(DialogOpen(screen));
        Assert.DoesNotContain(SaveCall, Server.Calls);
    }

    [Fact]
    public void A_date_can_be_cleared()
    {
        Server.Done(SaveCall);
        var screen = OpenDialog();

        screen.Button("Clear date").Click();
        screen.TestId("card-dialog-save").Click();

        screen.WaitForAssertion(() => Assert.Null(Server.Sent<UpdateCardRequest>(SaveCall).DueDate));
    }

    [Fact]
    public void A_card_without_a_title_is_not_saved()
    {
        var screen = OpenDialog();
        screen.TestId("card-dialog-title").Change("  ");

        screen.TestId("card-dialog-save").Click();

        Assert.Contains("A card title has 1 to 200 characters.", screen.Markup);
        Assert.DoesNotContain(SaveCall, Server.Calls);
    }

    [Fact]
    public void While_saving_the_dialog_is_locked_and_stays_open()
    {
        var release = Server.Holds(SaveCall);
        var screen = OpenDialog();

        screen.TestId("card-dialog-save").Click();
        var dialog = screen.Find("fluent-dialog");
        dialog.TriggerEvent("ondialogtoggle", new DialogToggleEventArgs { Id = dialog.Id, Type = "toggle", OldState = "open", NewState = "closed" });

        Assert.True(DialogOpen(screen));
        foreach (var field in new[] { "card-dialog-title", "card-dialog-description", "card-dialog-list", "card-dialog-save", "card-dialog-remove" })
        {
            Assert.True(screen.TestId(field).IsDisabled(), field);
        }

        Assert.True(screen.Button("Cancel").IsDisabled());
        Assert.True(Labelled(screen, "Due date").IsDisabled());
        Assert.All(screen.TestId("card-dialog").QuerySelectorAll("fluent-checkbox, fluent-button"), e => Assert.True(e.IsDisabled(), e.OuterHtml));
        release.SetResult();
        screen.WaitForAssertion(() => Assert.False(DialogOpen(screen)));
    }

    [Fact]
    public void A_failed_save_keeps_the_input_and_can_be_tried_again()
    {
        Server.Unreachable(SaveCall);
        var screen = OpenDialog();
        screen.TestId("card-dialog-title").Change("Pricing");
        screen.TestId("card-dialog-save").Click();
        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        Assert.Equal("Pricing", screen.TestId("card-dialog-title").GetAttribute("value"));
        var first = Server.Sent<UpdateCardRequest>(SaveCall);

        screen.Button("Try again").Click();
        screen.WaitForAssertion(() => Assert.Equal(2, Server.Calls.Count(c => c == SaveCall)));
        Assert.Equal(first.ChangeId, Server.Sent<UpdateCardRequest>(SaveCall).ChangeId);

        // Different content is a different change.
        screen.TestId("card-dialog-title").Change("Prices");
        Server.Done(SaveCall);
        screen.TestId("card-dialog-save").Click();
        screen.WaitForAssertion(() => Assert.False(DialogOpen(screen)));
        Assert.NotEqual(first.ChangeId, Server.Sent<UpdateCardRequest>(SaveCall).ChangeId);
    }

    [Fact]
    public void Saving_a_changed_card_is_refused_and_reload_shows_it_as_it_is_now()
    {
        Server.Refuses(SaveCall, HttpStatusCode.Conflict, "card_changed", "Someone else has changed this card.");
        var screen = OpenDialog();
        screen.TestId("card-dialog-title").Change("Mine");
        screen.TestId("card-dialog-save").Click();
        screen.WaitForAssertion(() => Assert.Contains("Someone else has changed this card.", screen.Markup));
        Assert.Equal("Mine", screen.TestId("card-dialog-title").GetAttribute("value"));
        var theirs = Sample.Pricing with { Title = "Theirs", Version = 4 };
        Server.Answers(Sample.Read, Sample.Board(true, Sample.Backlog with { Cards = [theirs] }, Sample.Done));

        screen.Button("Reload").Click();

        screen.WaitForAssertion(() => Assert.Equal("Theirs", screen.TestId("card-dialog-title").GetAttribute("value")));
        Assert.DoesNotContain("Someone else has changed this card.", screen.Markup);
        Server.Done(SaveCall);
        screen.TestId("card-dialog-save").Click();
        screen.WaitForAssertion(() => Assert.Equal(4, Server.Sent<UpdateCardRequest>(SaveCall).Version));
    }

    [Fact]
    public void Reload_closes_the_dialog_when_the_card_was_removed()
    {
        Server.Refuses(SaveCall, HttpStatusCode.Conflict, "card_changed", "Someone else has changed this card.");
        var screen = OpenDialog();
        screen.TestId("card-dialog-save").Click();
        screen.WaitForAssertion(() => Assert.Contains("Someone else has changed this card.", screen.Markup));
        Server.Answers(Sample.Read, Sample.Board(true, Sample.Backlog with { Cards = [] }, Sample.Done));

        screen.Button("Reload").Click();

        screen.WaitForAssertion(() => Assert.False(DialogOpen(screen)));
        Assert.Contains("The card was removed.", screen.Markup);
    }

    [Fact]
    public void Remove_card_archives_it_in_one_click()
    {
        var call = Sample.Call("DELETE", $"cards/{Sample.Pricing.Id}");
        Server.Done(call);
        var screen = OpenDialog();

        screen.TestId("card-dialog-remove").Click();

        screen.WaitForAssertion(() => Assert.False(DialogOpen(screen)));
        Assert.Contains(call, Server.Calls);
    }

    [Fact]
    public void A_failed_removal_is_tried_again_as_a_removal()
    {
        var call = Sample.Call("DELETE", $"cards/{Sample.Pricing.Id}");
        Server.Unreachable(call);
        var screen = OpenDialog();
        screen.TestId("card-dialog-remove").Click();
        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        Server.Done(call);

        screen.Button("Try again").Click();

        screen.WaitForAssertion(() => Assert.False(DialogOpen(screen)));
        Assert.DoesNotContain(SaveCall, Server.Calls);
    }

    [Fact]
    public void Checklist_items_are_added_ticked_renamed_and_removed_before_saving()
    {
        Server.Done(SaveCall);
        var screen = OpenDialog();

        screen.Button("Add an item").Click();
        Labelled(screen, "New item").Change("Ask Bob");
        Labelled(screen, "New item").KeyDown("Enter");
        Tick(screen, "Done: Review with sales").Change(true);
        screen.Button("Rename item Review with sales").Click();
        Labelled(screen, "Item text").Change("Review with all");
        screen.Button("Remove item Compare layouts").Click();
        Assert.Equal("1 of 2", screen.Find(".checklist-count").TextContent.Trim());
        Assert.DoesNotContain(SaveCall, Server.Calls);
        screen.TestId("card-dialog-save").Click();

        screen.WaitForAssertion(() => Assert.False(DialogOpen(screen)));
        var items = Server.Sent<UpdateCardRequest>(SaveCall).Checklist;
        Assert.Equal([("Review with all", true), ("Ask Bob", false)], items.Select(i => (i.Text, i.Done)));
        Assert.Equal(Sample.Pricing.Checklist[1].Id, items[0].Id);
    }

    [Fact]
    public void Enter_and_Esc_while_a_character_is_composed_leave_the_item_fields_alone()
    {
        var screen = OpenDialog();
        screen.Button("Add an item").Click();
        Labelled(screen, "New item").Change("にほん");

        Labelled(screen, "New item").KeyDown(new KeyboardEventArgs { Key = "Enter", IsComposing = true });
        Labelled(screen, "New item").KeyDown(new KeyboardEventArgs { Key = "Escape", IsComposing = true });

        Assert.Equal("にほん", Labelled(screen, "New item").GetAttribute("value"));
        Assert.Equal(2, screen.FindAll(".item-text").Count);

        screen.Button("Rename item Compare layouts").Click();
        Labelled(screen, "Item text").KeyDown(new KeyboardEventArgs { Key = "Enter", IsComposing = true });

        Assert.Equal("Compare layouts", Labelled(screen, "Item text").GetAttribute("value"));
    }

    [Fact]
    public void A_typed_item_that_was_not_added_yet_is_saved_too()
    {
        Server.Done(SaveCall);
        var screen = OpenDialog();
        screen.Button("Add an item").Click();
        Labelled(screen, "New item").Change("Half typed");

        screen.TestId("card-dialog-save").Click();

        screen.WaitForAssertion(() => Assert.Equal("Half typed", Server.Sent<UpdateCardRequest>(SaveCall).Checklist[^1].Text));
    }

    private void AssertFocused(string id) =>
        Assert.Equal(id, JSInterop.Invocations["taskBoard.focus"].LastOrDefault().Arguments?[0]);

    [Fact]
    public void Esc_on_the_button_beside_a_new_item_closes_the_field_and_the_focus_goes_back()
    {
        var screen = OpenDialog();
        screen.Button("Add an item").Click();

        screen.Button("Add").KeyDown("Escape");

        Assert.False(screen.Has("[aria-label='New item']"));
        AssertFocused("add-item");
    }

    [Fact]
    public void Ending_the_rename_of_an_item_puts_the_focus_back_on_its_button()
    {
        var screen = OpenDialog();
        screen.Button("Rename item Compare layouts").Click();

        Labelled(screen, "Item text").KeyDown("Enter");

        AssertFocused($"rename-item-{Sample.Pricing.Checklist[0].Id}");
    }

    [Fact]
    public void Closing_a_label_form_puts_the_focus_back_on_the_button_that_opened_it()
    {
        var screen = OpenDialog();
        screen.Button("Add a label").Click();
        screen.Button("New label").Click();

        Labelled(screen, "New label name").KeyDown("Escape");
        AssertFocused("new-label");

        screen.Button("Rename label Design").Click();
        Labelled(screen, "Label name").KeyDown("Escape");
        AssertFocused($"rename-label-{Sample.Design.Id}");
    }

    [Fact]
    public void Labels_and_assignees_wait_for_Save()
    {
        Server.Done(SaveCall);
        var screen = OpenDialog();

        screen.Button("Add a label").Click();
        Tick(screen, "Label Content").Change(true);
        Tick(screen, "Label Design").Change(false);
        screen.Button("Assign a member").Click();
        Tick(screen, "Assign Bob Lind").Change(true);
        Assert.Equal("Content", screen.Find(".chosen-labels").TextContent.Trim());
        Assert.Equal(["Alice Berg", "Bob Lind"], screen.FindAll(".assigned li .name").Select(n => n.TextContent.Trim()));
        Assert.DoesNotContain(SaveCall, Server.Calls);
        screen.TestId("card-dialog-save").Click();

        screen.WaitForAssertion(() => Assert.False(DialogOpen(screen)));
        var sent = Server.Sent<UpdateCardRequest>(SaveCall);
        Assert.Equal([Sample.Content.Id], sent.LabelIds);
        Assert.Equal(new[] { Sample.Alice.Id, Sample.Bob.Id }.Order(), sent.AssigneeIds.Order());
    }

    [Fact]
    public void A_new_label_takes_effect_at_once()
    {
        var call = Sample.Call("POST", "labels");
        Server.Done(call);
        var screen = OpenDialog();
        screen.TestId("card-dialog-title").Change("Unsaved");
        screen.Button("Add a label").Click();
        screen.Button("New label").Click();
        var research = new LabelDto(Guid.NewGuid(), "Research", LabelColor.Teal);
        Server.Answers(Sample.Read, Sample.Board() with { Labels = [Sample.Content, Sample.Design, research] });

        Labelled(screen, "New label name").Change("Research");
        Labelled(screen, "New label name").KeyDown("Enter");

        screen.WaitForAssertion(() => Assert.NotNull(Tick(screen, "Label Research")));
        Assert.Equal("Research", Server.Sent<CreateLabelRequest>(call).Name);
        Assert.Equal("Unsaved", screen.TestId("card-dialog-title").GetAttribute("value"));
    }

    [Fact]
    public void A_board_that_cannot_be_loaded_again_says_so_inside_the_dialog()
    {
        Server.Done(Sample.Call("POST", "labels"));
        var screen = OpenDialog();
        screen.Button("Add a label").Click();
        screen.Button("New label").Click();
        Server.Unreachable(Sample.Read);
        Labelled(screen, "New label name").Change("Research");

        Labelled(screen, "New label name").KeyDown("Enter");

        screen.WaitForAssertion(
            () => Assert.Contains("The server cannot be reached.", screen.TestId("card-dialog").TextContent), TimeSpan.FromSeconds(3));
        Assert.Single(screen.FindAll(".notice"));
        var research = new LabelDto(Guid.NewGuid(), "Research", LabelColor.Teal);
        Server.Answers(Sample.Read, Sample.Board() with { Labels = [Sample.Content, Sample.Design, research] });
        screen.Button("Try again").Click();
        screen.WaitForAssertion(() => Assert.NotNull(Tick(screen, "Label Research")));
        Assert.False(screen.Has(".notice"));
    }

    [Fact]
    public void A_label_in_another_colour_keeps_its_id_when_it_is_sent_again()
    {
        var call = Sample.Call("POST", "labels");
        Server.Unreachable(call);
        var screen = OpenDialog();
        screen.Button("Add a label").Click();
        screen.Button("New label").Click();
        Labelled(screen, "New label name").Change("Legal");
        List<CreateLabelRequest> Sent() =>
            [.. Server.Requests.Where(r => r.Call == call).Select(r => System.Text.Json.JsonSerializer.Deserialize<CreateLabelRequest>(r.Body, System.Text.Json.JsonSerializerOptions.Web)!)];
        void Submit(int times)
        {
            screen.Button("Create label").Click();
            screen.WaitForAssertion(() => Assert.False(screen.Button("Create label").IsDisabled()));
            Assert.Equal(times, Sent().Count);
        }

        Submit(1);
        var dropdown = screen.Find(".name-form fluent-dropdown");
        var teal = dropdown.QuerySelectorAll("fluent-option").Single(o => o.TextContent.Trim() == "Teal");
        dropdown.TriggerEvent("ondropdownchange", new DropdownEventArgs { Id = dropdown.Id, SelectedOptions = teal.Id });
        Submit(2);
        Submit(3);

        // The same label sent again must not be taken for a second one with the same name.
        var sent = Sent();
        Assert.Equal([LabelColor.Teal, LabelColor.Teal], sent.Skip(1).Select(r => r.Color));
        Assert.NotEqual(sent[0].Id, sent[1].Id);
        Assert.Equal(sent[1].Id, sent[2].Id);
    }

    [Fact]
    public void Renaming_a_label_sends_the_name_it_replaces()
    {
        var call = Sample.Call("PUT", $"labels/{Sample.Design.Id}/name");
        Server.Done(call);
        var screen = OpenDialog();
        screen.Button("Add a label").Click();
        screen.Button("Rename label Design").Click();

        Labelled(screen, "Label name").Change("UX");
        Labelled(screen, "Label name").KeyDown("Enter");

        screen.WaitForAssertion(() => Assert.Equal(new RenameRequest("UX", "Design"), Server.Sent<RenameRequest>(call)));
    }
}

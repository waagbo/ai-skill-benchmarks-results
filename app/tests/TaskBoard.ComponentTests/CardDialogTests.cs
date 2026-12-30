using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public abstract class CardDialogTest : BoardPageTest
{
    protected static readonly Guid DraftItem = Guid.Parse("00000000-0000-0000-0000-0000000000d1");
    protected static readonly Guid SendItem = Guid.Parse("00000000-0000-0000-0000-0000000000d2");

    protected static readonly CardDetailDto Detail = new(
        Sample.Blog.Id,
        "Move the blog",
        "Keep the old addresses.",
        new DateOnly(2026, 12, 27),
        Sample.Doing,
        [Sample.Development.Id],
        [Sample.Alice.Id],
        [new(DraftItem, "Export", true), new(SendItem, "Import", false)],
        7,
        false);

    protected static readonly string CardUrl = $"{Sample.Url}/cards/{Sample.Blog.Id}";

    protected IRenderedComponent<BoardPage> OpenCard(CardDetailDto? card = null, BoardDto? board = null)
    {
        Server.Get(CardUrl, card ?? Detail);
        var screen = Open(board);
        Card(screen, Sample.Blog).Click();
        screen.WaitForElement(Id("card-dialog-title"));
        return screen;
    }

    protected static string Value(IRenderedComponent<BoardPage> screen, string testId) =>
        screen.Find(Id(testId)).GetAttribute("value") ?? "";

    protected static string Alert(IRenderedComponent<BoardPage> screen) =>
        screen.Find($"{Id("card-dialog")} [role=alert]").Text();

    protected static void Save(IRenderedComponent<BoardPage> screen) => screen.Find(Id("card-dialog-save")).Click();

    protected static bool IsOpen(IRenderedComponent<BoardPage> screen) =>
        screen.FindAll(Id("card-dialog")).Count > 0;

    protected static void Tick(IRenderedComponent<BoardPage> screen, string name, bool ticked) =>
        screen.Find($"{Id("card-dialog")} fluent-checkbox[aria-label='{name}']").Change(ticked);
}

public sealed class CardDialogTests : CardDialogTest
{
    [Fact]
    public void Opening_a_card_loads_it_and_shows_all_its_fields()
    {
        var held = Server.Hold("GET " + CardUrl);
        var screen = Open();

        Card(screen, Sample.Blog).Click();
        Assert.Contains("Loading", screen.Find($"{Id("card-dialog")} [role=status]").Text());
        held.Answer(HttpStatusCode.OK, Detail);

        screen.WaitForElement(Id("card-dialog-title"));
        Assert.Equal("Move the blog", Value(screen, "card-dialog-title"));
        Assert.Equal("Keep the old addresses.", Value(screen, "card-dialog-description"));
        Assert.Equal(Sample.Doing, screen.FindComponent<FluentSelect<ListDto, Guid>>().Instance.Value);
        Assert.Equal(new DateOnly(2026, 12, 27), screen.FindComponent<FluentDatePicker<DateOnly?>>().Instance.Value);
        Assert.Equal(["Development"], screen.FindAll(".card-side .chosen-labels .label").Select(l => l.Text()));
        Assert.Equal(["Alice Berg"], screen.FindAll(".card-side .chosen-members .name").Select(l => l.Text()));
        Assert.Equal(["Export", "Import"], screen.FindAll(".checklist .item-text").Select(i => i.Text()));
        Assert.Equal("1 of 2", screen.Find(".checklist-count").Text());
    }

    [Theory]
    [InlineData("Enter")]
    [InlineData(" ")]
    public void The_keyboard_opens_a_card(string key)
    {
        Server.Get(CardUrl, Detail);
        var screen = Open();
        Assert.Equal("0", Card(screen, Sample.Blog).GetAttribute("tabindex"));

        Card(screen, Sample.Blog).KeyDown(key);

        screen.WaitForElement(Id("card-dialog"));
    }

    [Fact]
    public async Task Save_stores_every_field_and_closes_the_dialog()
    {
        var screen = OpenCard();
        Server.On("PUT " + CardUrl);
        screen.Type(Id("card-dialog-title"), "Move the blog today");
        screen.Type(Id("card-dialog-description"), "All posts.");
        var list = screen.FindComponent<FluentSelect<ListDto, Guid>>().Instance;
        var date = screen.FindComponent<FluentDatePicker<DateOnly?>>().Instance;
        await screen.InvokeAsync(() => list.ValueChanged.InvokeAsync(Sample.Done));
        await screen.InvokeAsync(() => date.ValueChanged.InvokeAsync(new DateOnly(2027, 1, 5)));

        Save(screen);

        screen.WaitForAssertion(() => Assert.False(IsOpen(screen)));
        var sent = Server.BodyOf("PUT " + CardUrl);
        Assert.Equal("Move the blog today", sent.GetProperty("title").GetString());
        Assert.Equal("All posts.", sent.GetProperty("description").GetString());
        Assert.Equal(Sample.Done, sent.GetProperty("listId").GetGuid());
        Assert.Equal("2027-01-05", sent.GetProperty("due").GetString());
        Assert.Equal(7, sent.GetProperty("version").GetInt32());
        Assert.Equal(2, Server.Count("GET " + Sample.Url));
    }

    [Fact]
    public void Cancel_closes_and_nothing_is_stored()
    {
        var screen = OpenCard();
        screen.Type(Id("card-dialog-title"), "Changed");

        screen.Find($"{Id("card-dialog")} .cancel").Click();

        screen.WaitForAssertion(() => Assert.False(IsOpen(screen)));
        Assert.Empty(Server.Changes);
    }

    [Fact]
    public async Task Escape_closes_and_nothing_is_stored()
    {
        var screen = OpenCard();
        screen.Type(Id("card-dialog-title"), "Changed");

        await EscapeAsync(screen);

        screen.WaitForAssertion(() => Assert.False(IsOpen(screen)));
        Assert.Empty(Server.Changes);
    }

    [Fact]
    public void A_click_outside_cannot_close_the_dialog()
    {
        var screen = OpenCard();

        // Fluent UI's "alert" dialog has no light dismiss.
        Assert.Equal("alert", screen.Find("fluent-dialog").GetAttribute("type"));
    }

    [Fact]
    public void While_the_card_saves_the_dialog_stays_open_and_takes_no_input()
    {
        var screen = OpenCard();
        Server.Hold("PUT " + CardUrl);

        Save(screen);
        Save(screen);

        foreach (var testId in new[]
        {
            "card-dialog-title", "card-dialog-description", "card-dialog-list", "card-dialog-save",
            "card-dialog-remove",
        })
        {
            Assert.True(screen.Find(Id(testId)).IsOff(), testId);
        }

        Assert.All(screen.FindAll($"{Id("card-dialog")} fluent-button"), button => Assert.True(button.IsOff()));
        Assert.All(screen.FindAll($"{Id("card-dialog")} fluent-checkbox"), box => Assert.True(box.IsOff()));
        Assert.Contains(JSInterop.Invocations, call =>
            call.Identifier.EndsWith("Dialog.SetPreventEscapeClose") && Equals(call.Arguments[1], true));
        Assert.Equal(1, Server.Count("PUT " + CardUrl));
    }

    // Fluent UI only holds back an Escape that is pressed inside the dialog, and the pressed Save button,
    // now off, has lost the focus to the page.
    [Fact]
    public async Task A_dialog_that_Escape_closes_while_the_card_saves_opens_again_with_the_input()
    {
        var screen = OpenCard();
        var held = Server.Hold("PUT " + CardUrl);
        screen.Type(Id("card-dialog-title"), "Typed");
        Save(screen);
        var shown = Shown();

        await EscapeAsync(screen);

        Assert.True(IsOpen(screen));
        Assert.Equal(shown + 1, Shown());
        held.Fail();
        screen.WaitForAssertion(() => Assert.Contains("did not answer", Alert(screen)));
        Assert.Equal("Typed", Value(screen, "card-dialog-title"));
        await EscapeAsync(screen);
        screen.WaitForAssertion(() => Assert.False(IsOpen(screen)));

        int Shown() => JSInterop.Invocations.Count(call => call.Identifier.EndsWith("Dialog.Show"));
    }

    [Fact]
    public void A_save_that_fails_keeps_the_typed_text()
    {
        var screen = OpenCard();
        Server.Break("PUT " + CardUrl);
        screen.Type(Id("card-dialog-title"), "Typed");

        Save(screen);

        screen.WaitForAssertion(() => Assert.Contains("did not answer", Alert(screen)));
        Assert.Equal("Typed", Value(screen, "card-dialog-title"));
        Assert.False(screen.Find(Id("card-dialog-save")).IsOff());
    }

    [Fact]
    public void A_card_that_changed_meanwhile_keeps_the_typed_text_and_can_be_reloaded()
    {
        var screen = OpenCard();
        Server.Refuse("PUT " + CardUrl, HttpStatusCode.Conflict, ErrorCodes.CardChanged,
            "This card was changed after you opened it.");
        screen.Type(Id("card-dialog-title"), "Mine");

        Save(screen);

        screen.WaitForAssertion(() => Assert.Contains("changed after you opened it", Alert(screen)));
        Assert.Equal("Mine", Value(screen, "card-dialog-title"));
        Server.Get(CardUrl, Detail with { Title = "Theirs", Version = 8 });
        screen.Find($"{Id("card-dialog")} .reload-card").Click();

        screen.WaitForAssertion(() => Assert.Equal("Theirs", Value(screen, "card-dialog-title")));
        Assert.Empty(screen.FindAll($"{Id("card-dialog")} [role=alert]"));
    }

    [Theory]
    [InlineData("  ", "The card title cannot be empty.")]
    public void A_title_that_breaks_the_limits_is_explained_and_not_sent(string title, string message)
    {
        var screen = OpenCard();
        screen.Type(Id("card-dialog-title"), title);

        Save(screen);

        Assert.Contains(message, Alert(screen));
        Assert.Empty(Server.Changes);
    }

    [Fact]
    public void Remove_card_archives_it_at_once()
    {
        var screen = OpenCard();
        Server.On($"POST {CardUrl}/archive");
        ServerHas(Sample.Board(new ListDto(Sample.Doing, "In progress", [])));

        screen.Find(Id("card-dialog-remove")).Click();

        screen.WaitForAssertion(() => Assert.False(IsOpen(screen)));
        Assert.Empty(screen.FindAll(Id("card")));
        Assert.Equal([$"POST {CardUrl}/archive"], Server.Changes);
    }

    [Fact]
    public void A_card_that_cannot_be_loaded_says_so_and_can_be_tried_again()
    {
        Server.Break("GET " + CardUrl);
        var screen = Open();
        Card(screen, Sample.Blog).Click();
        screen.WaitForAssertion(() => Assert.Contains("did not answer", Alert(screen)));

        Server.Get(CardUrl, Detail);
        screen.Find($"{Id("card-dialog")} .retry").Click();

        screen.WaitForElement(Id("card-dialog-title"));
    }

    [Fact]
    public void An_archived_card_opens_read_only()
    {
        var screen = OpenCard(Detail with { Archived = true });

        Assert.True(screen.Find(Id("card-dialog-title")).HasAttribute("readonly"));
        Assert.True(screen.Find(Id("card-dialog-description")).HasAttribute("readonly"));
        Assert.True(screen.Find(Id("card-dialog-list")).IsOff());
        Assert.All(screen.FindAll($"{Id("card-dialog")} fluent-checkbox"), box => Assert.True(box.IsOff()));
        Assert.Empty(screen.FindAll(Id("card-dialog-save")));
        Assert.Empty(screen.FindAll(Id("card-dialog-remove")));
        Assert.Empty(screen.FindAll(".add-item, .add-label, .assign, .rename-item, .remove-item"));
        Assert.Single(screen.FindAll($"{Id("card-dialog")} .restore"));
    }
}

public sealed class CardDialogChecklistTests : CardDialogTest
{
    private static (Guid?, string, bool)[] Sent(FakeServer server) =>
        [.. server.BodyOf("PUT " + CardUrl).GetProperty("checklist").EnumerateArray().Select(item => (
            item.GetProperty("id").ValueKind == System.Text.Json.JsonValueKind.Null
                ? (Guid?)null : item.GetProperty("id").GetGuid(),
            item.GetProperty("text").GetString()!,
            item.GetProperty("done").GetBoolean()))];

    private IRenderedComponent<BoardPage> Ready()
    {
        var screen = OpenCard();
        Server.On("PUT " + CardUrl);
        return screen;
    }

    [Fact]
    public void Items_are_added_one_after_another()
    {
        var screen = Ready();
        screen.Find(".add-item").Click();

        screen.Type(".new-item fluent-text-input", " Check links ");
        screen.Find("form.new-item").Submit();
        screen.Type(".new-item fluent-text-input", "Switch over");
        screen.Find("form.new-item").Submit();

        Assert.Equal("1 of 4", screen.Find(".checklist-count").Text());
        Save(screen);
        Assert.Equal(
            [(DraftItem, "Export", true), (SendItem, "Import", false), (null, "Check links", false), (null, "Switch over", false)],
            Sent(Server));
    }

    [Fact]
    public void Items_are_ticked_renamed_and_removed()
    {
        var screen = Ready();

        Tick(screen, "Import", true);
        Assert.Equal("2 of 2", screen.Find(".checklist-count").Text());
        screen.Find("[aria-label='Rename item Import']").Click();
        screen.Type(".checklist .item-edit fluent-text-input", "Import all");
        screen.Find("[aria-label='Remove item Export']").Click();

        Assert.Empty(Server.Changes);
        Save(screen);
        Assert.Equal([(SendItem, "Import all", true)], Sent(Server));
    }

    [Fact]
    public void An_item_that_was_typed_but_not_added_is_saved_too()
    {
        var screen = Ready();
        screen.Find(".add-item").Click();
        screen.Type(".new-item fluent-text-input", "Nearly forgotten");

        Save(screen);

        Assert.Equal("Nearly forgotten", Sent(Server)[^1].Item2);
    }

    [Fact]
    public void After_a_failed_save_the_field_for_a_new_item_is_empty_again()
    {
        var screen = OpenCard();
        Server.Break("PUT " + CardUrl);
        screen.Find(".add-item").Click();
        screen.Type(".new-item fluent-text-input", "Nearly forgotten");
        var field = screen.Find(".new-item fluent-text-input").Id;

        Save(screen);

        screen.WaitForAssertion(() => Assert.Contains("did not answer", Alert(screen)));
        Assert.Equal("Nearly forgotten", screen.FindAll(".checklist .item-text")[^1].Text());
        // Fluent UI does not clear a field that was typed in, so it has to be a new one.
        Assert.NotEqual(field, screen.Find(".new-item fluent-text-input").Id);
    }

    [Fact]
    public void Renaming_an_item_puts_the_focus_in_its_field()
    {
        var screen = OpenCard();
        var before = FocusMoves;

        screen.Find("[aria-label='Rename item Import']").Click();

        AssertFocusMovedTo(screen.Field(".checklist .item-edit fluent-text-input").Element, before);
    }

    [Fact]
    public void An_item_cannot_be_empty()
    {
        var screen = Ready();
        screen.Find("[aria-label='Rename item Import']").Click();
        screen.Type(".checklist .item-edit fluent-text-input", " ");

        Save(screen);

        Assert.Contains("A checklist item cannot be empty.", Alert(screen));
        Assert.Empty(Server.Changes);
    }
}

public sealed class CardDialogLabelAndAssigneeTests : CardDialogTest
{
    private IRenderedComponent<BoardPage> Picker()
    {
        var screen = OpenCard();
        screen.Find(".add-label").Click();
        return screen;
    }

    private static IEnumerable<string> Chosen(IRenderedComponent<BoardPage> screen) =>
        screen.FindAll(".card-side .chosen-labels .label").Select(l => l.Text());

    [Fact]
    public void Labels_are_put_on_the_card_and_taken_off()
    {
        var screen = Picker();
        Server.On("PUT " + CardUrl);

        Tick(screen, "Content", true);
        Tick(screen, "Development", false);

        Assert.Equal(["Content"], Chosen(screen));
        Save(screen);
        Assert.Equal([Sample.Content.Id],
            Server.BodyOf("PUT " + CardUrl).GetProperty("labelIds").EnumerateArray().Select(i => i.GetGuid()));
    }

    [Fact]
    public async Task A_new_label_is_stored_at_once_and_put_on_the_card()
    {
        var screen = Picker();
        var bug = new LabelDto(Guid.NewGuid(), "Bug", LabelColor.Pink);
        Server.On($"POST {Sample.Url}/labels", HttpStatusCode.Created, new CreatedDto(bug.Id));
        ServerHas(Sample.Default() with { Labels = [bug, Sample.Content, Sample.Development] });
        screen.Type(".new-label fluent-text-input", "Bug");
        var color = screen.FindComponent<FluentSelect<LabelColor, LabelColor>>().Instance;
        await screen.InvokeAsync(() => color.ValueChanged.InvokeAsync(LabelColor.Pink));

        screen.Find("form.new-label").Submit();

        screen.WaitForAssertion(() => Assert.Equal(["Development", "Bug"], Chosen(screen)));
        var sent = Server.BodyOf($"POST {Sample.Url}/labels");
        Assert.Equal(("Bug", (int)LabelColor.Pink),
            (sent.GetProperty("name").GetString(), sent.GetProperty("color").GetInt32()));
        screen.Find($"{Id("card-dialog")} .cancel").Click();
        Assert.Contains(screen.FindAll(".filters [data-label]"), chip => chip.Text() == "Bug");
    }

    [Fact]
    public void A_label_is_renamed_at_once()
    {
        var screen = Picker();
        Server.On($"PUT {Sample.Url}/labels/{Sample.Content.Id}");
        screen.Find("[aria-label='Rename label Content']").Click();
        screen.Type(".rename-label fluent-text-input", "Copy");
        ServerHas(Sample.Default() with { Labels = [Sample.Content with { Name = "Copy" }, Sample.Development] });

        screen.Find("form.rename-label").Submit();

        screen.WaitForAssertion(() => Assert.Empty(screen.FindAll("form.rename-label")));
        Assert.Equal("Copy", Server.BodyOf($"PUT {Sample.Url}/labels/{Sample.Content.Id}").GetProperty("name").GetString());
    }

    [Fact]
    public void Renaming_a_label_puts_the_focus_in_the_name_field()
    {
        var screen = Picker();
        var before = FocusMoves;

        screen.Find("[aria-label='Rename label Content']").Click();

        AssertFocusMovedTo(screen.Field(".rename-label fluent-text-input").Element, before);
    }

    [Fact]
    public void A_name_that_is_taken_says_so_and_stays_typed()
    {
        var screen = Picker();
        Server.Refuse($"POST {Sample.Url}/labels", HttpStatusCode.Conflict, ErrorCodes.LabelExists,
            "This board already has a label with this name.");
        screen.Type(".new-label fluent-text-input", "content");
        var before = FocusMoves;
        var field = screen.Find(".new-label fluent-text-input").Id;

        screen.Find("form.new-label").Submit();

        screen.WaitForAssertion(() => Assert.Contains("already has a label", Alert(screen)));
        Assert.Equal("content", screen.Find(".new-label fluent-text-input").GetAttribute("value"));
        AssertFocusMovedTo(screen.Field(".new-label fluent-text-input").Element, before);
        Assert.NotEqual(field, screen.Find(".new-label fluent-text-input").Id);
    }

    [Fact]
    public void A_refused_rename_keeps_the_name_and_the_focus()
    {
        var screen = Picker();
        Server.Refuse($"PUT {Sample.Url}/labels/{Sample.Content.Id}", HttpStatusCode.Conflict, ErrorCodes.LabelExists,
            "This board already has a label with this name.");
        screen.Find("[aria-label='Rename label Content']").Click();
        screen.Type(".rename-label fluent-text-input", "Development");
        var before = FocusMoves;
        var field = screen.Find(".rename-label fluent-text-input").Id;

        screen.Find("form.rename-label").Submit();

        screen.WaitForAssertion(() => Assert.Contains("already has a label", Alert(screen)));
        Assert.Equal("Development", screen.Find(".rename-label fluent-text-input").GetAttribute("value"));
        AssertFocusMovedTo(screen.Field(".rename-label fluent-text-input").Element, before);
        Assert.NotEqual(field, screen.Find(".rename-label fluent-text-input").Id);
    }

    [Fact]
    public void Save_does_not_throw_away_a_label_name_that_was_not_created()
    {
        var screen = Picker();
        screen.Type(".new-label fluent-text-input", "Bug");

        Save(screen);

        Assert.Contains("Create the new label or clear its name", Alert(screen));
        Assert.Empty(Server.Changes);
    }

    // Save refuses for a typed name, so the name must stay in sight.
    [Fact]
    public void The_label_picker_does_not_close_over_a_typed_name()
    {
        var screen = Picker();
        screen.Type(".new-label fluent-text-input", "Bug");

        screen.Find(".add-label").Click();

        Assert.Single(screen.FindAll(".new-label"));
        screen.Type(".new-label fluent-text-input", "");
        screen.Find(".add-label").Click();
        Assert.Empty(screen.FindAll(".new-label"));
    }

    [Fact]
    public void Save_does_not_throw_away_a_new_name_typed_for_a_label()
    {
        var screen = Picker();
        screen.Find("[aria-label='Rename label Content']").Click();
        screen.Type(".rename-label fluent-text-input", "Copy");

        Save(screen);

        Assert.Contains("Rename the label or cancel", Alert(screen));
        Assert.Empty(Server.Changes);
        screen.Find(".rename-label .cancel").Click();
        Server.On("PUT " + CardUrl);
        Save(screen);
        screen.WaitForAssertion(() => Assert.False(IsOpen(screen)));
    }

    [Fact]
    public void Members_are_assigned_and_unassigned()
    {
        var screen = OpenCard();
        Server.On("PUT " + CardUrl);
        screen.Find(".assign").Click();

        Tick(screen, "Bob Lind", true);
        Tick(screen, "Alice Berg", false);

        Assert.Equal(["Bob Lind"], screen.FindAll(".card-side .chosen-members .name").Select(l => l.Text()));
        Save(screen);
        Assert.Equal([Sample.Bob.Id],
            Server.BodyOf("PUT " + CardUrl).GetProperty("assigneeIds").EnumerateArray().Select(i => i.GetGuid()));
    }

    [Fact]
    public void Someone_who_left_the_board_is_not_sent_again_so_the_next_save_goes_through()
    {
        var screen = OpenCard();
        screen.Find(".assign").Click();
        Tick(screen, "Bob Lind", true);
        Server.Refuse("PUT " + CardUrl, HttpStatusCode.Conflict, ErrorCodes.NotAMember,
            "Someone you assigned is no longer on this board.");
        ServerHas(Sample.Default() with { Members = [Sample.Alice] });
        Save(screen);
        screen.WaitForAssertion(() => Assert.Contains("no longer on this board", Alert(screen)));
        Server.On("PUT " + CardUrl);

        Save(screen);

        screen.WaitForAssertion(() => Assert.False(IsOpen(screen)));
        Assert.Equal([Sample.Alice.Id],
            Server.BodyOf("PUT " + CardUrl).GetProperty("assigneeIds").EnumerateArray().Select(i => i.GetGuid()));
    }
}

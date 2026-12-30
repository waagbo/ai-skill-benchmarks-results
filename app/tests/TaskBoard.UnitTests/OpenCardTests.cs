using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

/// <summary>What an open card dialog does when someone else changes the card.</summary>
public sealed class OpenCardTests
{
    private static readonly Guid Item = Guid.NewGuid();

    private static readonly CardDetail Card = new(
        Guid.NewGuid(), Guid.NewGuid(), "Title", "Description", new DateOnly(2026, 12, 30), 3,
        [new ChecklistItemDto(Item, "Step", false)], [Guid.NewGuid()], [Guid.NewGuid()]);

    [Theory]
    [InlineData(3, false, CardNews.None)]
    [InlineData(3, true, CardNews.None)]
    [InlineData(4, false, CardNews.Show)]
    [InlineData(4, true, CardNews.Warn)]
    public void A_newer_card_is_shown_unless_there_is_unsaved_input(int current, bool unsaved, CardNews news) =>
        Assert.Equal(news, CardChanges.Read(seenVersion: 3, current, unsaved));

    public static TheoryData<string, Action<CardEdit>> Edits => new()
    {
        { "title", e => e.Title += "x" },
        { "description", e => e.Description = "" },
        { "list", e => e.ListId = Guid.NewGuid() },
        { "due date", e => e.DueDate = null },
        { "tick", e => e.Checklist[0].Done = true },
        { "item text", e => e.Checklist[0].Text = "Other" },
        { "new item", e => e.AddItem("Another") },
        { "removed item", e => e.Checklist.Clear() },
        { "label", e => e.SetLabel(Guid.NewGuid(), true) },
        { "assignee", e => e.SetAssignee(e.AssigneeIds[0], false) },
    };

    [Theory]
    [MemberData(nameof(Edits))]
    public void Anything_typed_or_chosen_is_unsaved(string what, Action<CardEdit> change)
    {
        var edit = new CardEdit(Card);
        Assert.False(edit.HasChanges, what);

        change(edit);

        Assert.True(edit.HasChanges, what);
    }

    [Fact]
    public void Changing_a_value_back_leaves_nothing_unsaved()
    {
        var edit = new CardEdit(Card);
        edit.Title = "Other";
        edit.Title = "Title";

        Assert.False(edit.HasChanges);
    }

    // A focused Fluent input goes on showing its old text, so a changed value needs a new input.
    [Fact]
    public void Only_fields_whose_value_changed_get_a_new_input()
    {
        var shown = new CardEdit(Card);
        var newer = Card with { Version = 4, Title = "New title" };

        var edit = CardEdit.Following(shown, newer);

        Assert.Equal((4, "New title", false), (edit.Version, edit.Title, edit.HasChanges));
        Assert.Equal((1, 0, 0, 0), (edit.TitleRound, edit.DescriptionRound, edit.ListRound, edit.DueRound));
        Assert.Equal(0, edit.Checklist[0].Round);

        var again = CardEdit.Following(edit, newer with
        {
            Version = 5,
            Description = "New",
            ListId = Guid.NewGuid(),
            DueDate = null,
            Checklist = [new ChecklistItemDto(Item, "Reworded", false)],
        });

        Assert.Equal((1, 1, 1, 1), (again.TitleRound, again.DescriptionRound, again.ListRound, again.DueRound));
        Assert.Equal(1, again.Checklist[0].Round);
    }

    [Fact]
    public void Unsent_text_is_what_the_open_forms_hold_right_now()
    {
        var drafts = new Drafts();
        var comment = "";
        var item = "half an item";
        using var first = drafts.Add("New comment", () => comment);
        var second = drafts.Add("Checklist item", () => item);

        Assert.Equal([new TypedText("Checklist item", "half an item")], drafts.Read());

        comment = "  Almost ";
        second.Dispose();

        Assert.Equal([new TypedText("New comment", "  Almost ")], drafts.Read());
    }
}

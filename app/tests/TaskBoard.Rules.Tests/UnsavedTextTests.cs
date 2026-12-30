using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class UnsavedTextTests
{
    private static readonly CardDto Saved = new()
    {
        Id = Guid.NewGuid(),
        ListId = Guid.NewGuid(),
        Title = "Fix the menu",
        Description = "It overlaps.",
        DueDate = null,
        Checklist = [new ChecklistItemDto(Guid.NewGuid(), "Find the cause", false)],
        LabelIds = [],
        AssigneeIds = [],
        CommentCount = 0,
        Version = 1,
    };

    [Fact]
    public void A_title_and_a_description_typed_over_are_unsaved_text()
    {
        var draft = SaveCardRequest.From(Saved);
        draft.Title = "Fix the header menu";
        draft.Description = "It overlaps.\nOnly on phones.";

        Assert.Equal(
            [new(TypedField.Title, "Fix the header menu"),
             new(TypedField.Description, "It overlaps.\nOnly on phones.")],
            UnsavedText.Of(Saved, draft));
    }

    [Fact]
    public void Checklist_items_added_or_typed_over_are_unsaved_text_in_their_order()
    {
        var draft = SaveCardRequest.From(Saved);
        draft.Checklist[0].Text = "Find the real cause";
        draft.Checklist.Add(new ChecklistItemDraft { Text = "Test on a phone", Done = false });

        Assert.Equal(
            [new(TypedField.ChecklistItem, "Find the real cause"),
             new(TypedField.ChecklistItem, "Test on a phone")],
            UnsavedText.Of(Saved, draft));
    }

    [Fact]
    public void A_due_date_entered_and_not_saved_is_unsaved_text_written_as_the_board_shows_dates()
    {
        var draft = SaveCardRequest.From(Saved);
        draft.DueDate = new DateOnly(2027, 1, 5);

        Assert.Equal([new(TypedField.DueDate, "5 Jan 2027")], UnsavedText.Of(Saved, draft));
    }

    [Fact]
    public void Nothing_is_unsaved_text_where_nothing_has_been_typed()
    {
        var draft = SaveCardRequest.From(Saved);
        draft.Title = "";
        draft.Checklist[0].Done = true;
        draft.Checklist.Add(new ChecklistItemDraft { Text = "  ", Done = false });

        Assert.Empty(UnsavedText.Of(Saved, draft));
    }
}

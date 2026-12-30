using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public sealed class StrandedTextTests
{
    private static readonly Guid List = Guid.NewGuid();

    private static BoardDetail Board(BoardRole role, params Guid[] lists) =>
        new(Guid.NewGuid(), "Board", role, [], [], [.. lists.Select(id => new ListDto(id, "List", []))]);

    [Fact]
    public void A_form_can_send_while_its_list_is_there_and_the_user_may_change_things()
    {
        Assert.Null(Stranding.Why(Board(BoardRole.Editor, List), List));
        Assert.Null(Stranding.Why(Board(BoardRole.Owner), list: null));
    }

    [Fact]
    public void Otherwise_there_is_a_reason()
    {
        Assert.Equal("The list has been removed.", Stranding.Why(Board(BoardRole.Editor), List));
        Assert.Equal("You can now only view this board.", Stranding.Why(Board(BoardRole.Viewer, List), List));
        Assert.Equal("You can now only view this board.", Stranding.Why(Board(BoardRole.Viewer), list: null));
        Assert.Equal("This is no longer available.", Stranding.Why(next: null, List));
    }

    [Fact]
    public void The_typed_text_of_a_card_is_what_differs_from_the_card()
    {
        var edit = new CardEdit(new CardDetail(
            Guid.NewGuid(), List, "Title", "Description", null, 1,
            [new ChecklistItemDto(Guid.NewGuid(), "Kept", false), new ChecklistItemDto(Guid.NewGuid(), "Reworded", false)], [], []));
        Assert.Empty(edit.Typed());

        edit.Title = "New title";
        edit.Description = "Longer description";
        edit.Checklist[0].Done = true; // chosen, not typed
        edit.Checklist[1].Text = "Better words";
        edit.AddItem("One more");

        Assert.Equal(
            ["Title: New title", "Description: Longer description", "Checklist item: Better words", "Checklist item: One more"],
            edit.Typed().Select(t => $"{t.Label}: {t.Text}"));
    }

    [Fact]
    public void A_form_remembers_which_list_it_is_in()
    {
        var drafts = new Drafts();
        using var form = drafts.Add("New card", () => "half", List);

        Assert.Equal(List, Assert.Single(drafts.Read()).ListId);
    }
}

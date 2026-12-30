using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public sealed class CardEditTests
{
    private static readonly CardDetail Card = new(
        Guid.NewGuid(), Guid.NewGuid(), "Title", "Text", new DateOnly(2027, 1, 1), 7,
        [new(Guid.NewGuid(), "One", true), new(Guid.NewGuid(), "Two", false)],
        [Guid.NewGuid()], [Guid.NewGuid()]);

    [Fact]
    public void Saves_the_edits_against_the_version_the_dialog_was_opened_with()
    {
        var edit = new CardEdit(Card) { Title = "New", DueDate = null };

        var request = edit.ToRequest();

        Assert.Equal((7, "New", "Text", Card.ListId, (DateOnly?)null),
            (request.Version, request.Title, request.Description, request.ListId, request.DueDate));
        Assert.Equal(Card.Checklist, request.Checklist);
    }

    [Fact]
    public void Checklist_changes_stay_in_the_dialog_until_saved()
    {
        var edit = new CardEdit(Card);

        edit.Checklist[1].Done = true;
        edit.AddItem("Three");
        edit.Checklist.RemoveAt(0);

        Assert.Equal((1, 2), (edit.ItemsDone, edit.Checklist.Count));
        Assert.Equal([new(Card.Checklist[1].Id, "Two", true), new(null, "Three", false)], edit.ToRequest().Checklist);
    }

    [Fact]
    public void Ticking_a_label_adds_it_after_the_ones_already_there()
    {
        var edit = new CardEdit(Card);
        var added = Guid.NewGuid();

        edit.SetLabel(added, true);
        edit.SetLabel(added, true);
        Assert.Equal([Card.LabelIds[0], added], edit.ToRequest().LabelIds);

        edit.SetLabel(Card.LabelIds[0], false);
        Assert.Equal([added], edit.ToRequest().LabelIds);
    }

    [Fact]
    public void Assigning_adds_a_member_once_and_unassigning_removes_them()
    {
        var edit = new CardEdit(Card);
        var added = Guid.NewGuid();

        edit.SetAssignee(added, true);
        edit.SetAssignee(added, true);
        edit.SetAssignee(Card.AssigneeIds[0], false);

        Assert.Equal([added], edit.ToRequest().AssigneeIds);
    }
}

using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Rules;
using Xunit;

namespace TaskBoard.UnitTests;

public sealed class CardEditRuleTests
{
    [Fact]
    public void Every_field_can_be_changed()
    {
        var card = Make.Card();
        var (label, person) = (Guid.NewGuid(), Guid.NewGuid());
        var due = new DateOnly(2030, 5, 17);

        var error = CardRules.Edit(
            card,
            Make.Unchanged(card) with
            {
                Title = "  New title ",
                Description = "one\r\ntwo\n",
                DueDate = due,
                LabelIds = [label, label],
                AssigneeIds = [person],
                Checklist = [new ChecklistItemDto(null, " first ", true)],
            },
            Make.Board(card, labels: [label], members: [person]));

        Assert.Null(error);
        Assert.Equal("New title", card.Title);
        Assert.Equal("one\ntwo", card.Description);
        Assert.Equal(due, card.DueDate);
        Assert.Equal([label], card.Labels.Select(l => l.LabelId));
        Assert.Equal([person], card.Assignees.Select(a => a.UserId));
        Assert.Equal([("first", true)], card.Checklist.Select(i => (i.Text, i.Done)));
        Assert.Equal(8, card.Version);
    }

    [Fact]
    public void Labels_and_assignees_keep_the_order_they_were_given()
    {
        var card = Make.Card();
        var (first, second) = (Guid.NewGuid(), Guid.NewGuid());
        var board = Make.Board(card, labels: [first, second], members: [first, second]);
        Assert.Null(CardRules.Edit(card, Make.Unchanged(card) with { LabelIds = [first], AssigneeIds = [first] }, board));

        Assert.Null(CardRules.Edit(card, Make.Unchanged(card) with { LabelIds = [second, first], AssigneeIds = [second, first] }, board));

        Assert.Equal([second, first], card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId));
        Assert.Equal([second, first], card.Assignees.OrderBy(a => a.Position).Select(a => a.UserId));
    }

    [Fact]
    public void Checklist_items_keep_their_identity_when_they_are_edited_and_reordered()
    {
        var card = Make.Card();
        var (keep, drop, move) = (Make.Item(card, "keep"), Make.Item(card, "drop"), Make.Item(card, "move"));

        Assert.Null(CardRules.Edit(
            card,
            Make.Unchanged(card) with
            {
                Checklist =
                [
                    new ChecklistItemDto(move.Id, "moved up", true),
                    new ChecklistItemDto(keep.Id, "keep", false),
                    new ChecklistItemDto(null, "new", false),
                ],
            },
            Make.Board(card)));

        Assert.Equal(["moved up", "keep", "new"], card.Checklist.Select(i => i.Text));
        Assert.Equal([0, 1, 2], card.Checklist.Select(i => i.Position));
        Assert.Equal([move, keep], card.Checklist.Take(2));
        Assert.DoesNotContain(drop, card.Checklist);
    }

    public static TheoryData<string, Func<UpdateCardRequest, UpdateCardRequest>> BadEdits() => new()
    {
        { "no title", r => r with { Title = "  " } },
        { "title too long", r => r with { Title = new string('x', Limits.CardTitle + 1) } },
        { "description too long", r => r with { Description = new string('x', Limits.CardDescription + 1) } },
        { "label of another board", r => r with { LabelIds = [Guid.NewGuid()] } },
        { "assignee who is not a member", r => r with { AssigneeIds = [Guid.NewGuid()] } },
        { "empty checklist item", r => r with { Checklist = [new ChecklistItemDto(null, " ", false)] } },
        { "missing checklist item", r => r with { Checklist = [null!] } },
        { "item of another card", r => r with { Checklist = [new ChecklistItemDto(Guid.NewGuid(), "x", false)] } },
        { "too many items", r => r with { Checklist = [.. Enumerable.Repeat(new ChecklistItemDto(null, "x", false), Limits.ChecklistItems + 1)] } },
        { "list of another board", r => r with { MoveToListId = Guid.NewGuid() } },
    };

    [Theory]
    [MemberData(nameof(BadEdits))]
    public void A_bad_edit_is_refused_and_changes_nothing(string why, Func<UpdateCardRequest, UpdateCardRequest> spoil)
    {
        var card = Make.Card();
        Make.Item(card, "as it was");

        // Also asks for a change that would be fine, to see that it is not applied on its own.
        var error = CardRules.Edit(card, spoil(Make.Unchanged(card) with { DueDate = new DateOnly(2030, 1, 1) }), Make.Board(card));

        Assert.True(error?.Failure == RuleFailure.Invalid, why);
        Assert.Null(card.DueDate);
        Assert.Equal("A card", card.Title);
        Assert.Equal(["as it was"], card.Checklist.Select(i => i.Text));
        Assert.Equal(7, card.Version);
    }
}

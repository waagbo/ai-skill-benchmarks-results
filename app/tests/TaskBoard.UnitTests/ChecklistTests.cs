using TaskBoard.Shared;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.UnitTests;

public sealed class ChecklistTests
{
    [Fact]
    public void Saved_items_are_edited_added_removed_and_ordered_as_sent()
    {
        var card = new Card { Title = "c" };
        var keep = new ChecklistItem { Text = "Keep", Position = 0 };
        var drop = new ChecklistItem { Text = "Drop", Position = 1 };
        card.Checklist.AddRange([keep, drop]);

        CardEdits.ApplyChecklist(card,
        [
            new(Guid.Empty, " New ", false),
            new(keep.Id, "Kept and renamed", true),
            new(Guid.Empty, "   ", false),
        ]);

        var items = card.Checklist.OrderBy(i => i.Position).ToList();
        Assert.Equal(["New", "Kept and renamed"], items.Select(i => i.Text));
        Assert.Same(keep, items[1]);
        Assert.True(keep.Done);
        Assert.DoesNotContain(drop, card.Checklist);
    }
}

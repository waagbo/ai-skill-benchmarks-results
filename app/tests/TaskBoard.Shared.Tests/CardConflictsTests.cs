using TaskBoard.Shared.Cards;

namespace TaskBoard.Shared.Tests;

public class CardConflictsTests
{
    [Theory]
    [InlineData(3, 3, false, false)]
    [InlineData(2, 3, false, true)]
    [InlineData(3, 3, true, true)]
    public void A_Save_is_refused_for_an_older_version_or_an_archived_Card(int opened, int current, bool archived, bool refused) =>
        Assert.Equal(refused, CardConflicts.RefusesSave(opened, current, archived));

    private static readonly Guid Backlog = Guid.NewGuid();
    private static readonly MoveCardRequest Drag = new(Guid.NewGuid(), null, Backlog, "m");

    [Fact]
    public void A_drag_of_a_Card_still_where_it_was_seen_is_accepted() =>
        Assert.Null(CardConflicts.DragRefusal(Drag, archived: false, Backlog, "m"));

    [Fact]
    public void A_drag_of_a_Card_archived_meanwhile_is_refused() =>
        Assert.Equal("The card has been archived since the board was loaded.",
            CardConflicts.DragRefusal(Drag, archived: true, Backlog, "m"));

    [Fact]
    public void A_drag_of_a_Card_moved_meanwhile_is_refused()
    {
        const string moved = "The card has been moved since the board was loaded.";

        Assert.Equal(moved, CardConflicts.DragRefusal(Drag, archived: false, Guid.NewGuid(), "m"));
        Assert.Equal(moved, CardConflicts.DragRefusal(Drag, archived: false, Backlog, "t"));
    }
}

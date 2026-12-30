using TaskBoard.Client.State;
using TaskBoard.Contracts;
using TaskBoard.Web.Domain;

namespace TaskBoard.UnitTests;

public sealed class OrderingTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), D = Guid.NewGuid();

    [Fact]
    public void Places_before_a_card() => Assert.Equal([A, C, B], Ordering.Place([A, B], C, B));

    [Fact]
    public void Places_at_the_end_without_one() => Assert.Equal([A, B, C], Ordering.Place([A, B], C, null));

    [Fact]
    public void Places_at_the_end_if_that_card_is_gone() => Assert.Equal([A, B, C], Ordering.Place([A, B], C, D));

    [Fact]
    public void Moves_a_card_that_is_already_there() => Assert.Equal([C, A, B], Ordering.Place([A, B, C], C, A));
}

public sealed class DropPositionTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), X = Guid.NewGuid();

    [Fact]
    public void Dragging_down_puts_the_card_after_the_one_under_the_pointer()
    {
        Assert.True(DropPosition.GoesAfter([A, B, C], A, B));
        Assert.Equal(C, DropPosition.Before([A, B, C], A, B));
        Assert.Null(DropPosition.Before([A, B, C], A, C));
    }

    [Fact]
    public void Dragging_up_puts_it_before()
    {
        Assert.False(DropPosition.GoesAfter([A, B, C], C, A));
        Assert.Equal(A, DropPosition.Before([A, B, C], C, A));
    }

    [Fact]
    public void From_another_list_it_goes_before() => Assert.Equal(B, DropPosition.Before([A, B, C], X, B));

    [Fact]
    public void On_the_free_space_of_a_list_it_goes_to_the_end() => Assert.Null(DropPosition.Before([A, B], X, null));

    private static BoardDetail Board(params (Guid List, Guid[] Cards)[] lists) => new(
        Guid.NewGuid(), "b", BoardRole.Owner, [], [],
        [.. lists.Select(l => new ListDto(l.List, "l", [.. l.Cards.Select(id => new CardSummary(id, "t", "", null, 1, [], [], 0, 0))]))]);

    private static Guid[] Ids(BoardDetail board, int list) => [.. board.Lists[list].Cards.Select(c => c.Id)];

    [Fact]
    public void Shows_a_move_before_the_server_has_answered()
    {
        var (from, to) = (Guid.NewGuid(), Guid.NewGuid());

        var moved = DropPosition.Apply(Board((from, [A, B]), (to, [C])), A, to, C);

        Assert.Equal([B], Ids(moved, 0));
        Assert.Equal([A, C], Ids(moved, 1));
    }

    [Fact]
    public void Knows_when_a_drop_changes_nothing()
    {
        var list = Guid.NewGuid();
        var board = Board((list, [A, B]));

        Assert.False(DropPosition.Changes(board, A, list, B));
        Assert.False(DropPosition.Changes(board, B, list, null));
        Assert.True(DropPosition.Changes(board, B, list, A));
    }
}

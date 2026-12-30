using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class MovesTests
{
    private static readonly Guid A = Id(1), B = Id(2), C = Id(3), H = Id(4), X = Id(5), Y = Id(6);
    private static readonly Guid Left = Id(101), Middle = Id(102), Right = Id(103);

    private static Guid Id(int n) => new(n, 0, 0, new byte[8]);

    private static bool All(Guid _) => true;

    private static bool NotHidden(Guid id) => id != H;

    private static CardOrder[] Board(Guid[] left, Guid[] middle, Guid[] right) =>
        [new(Left, left), new(Middle, middle), new(Right, right)];

    [Fact]
    public void Down_swaps_with_the_card_below() =>
        Assert.Equal(new CardMove(Left, 1), Moves.Step(Board([A, B, C], [], []), A, MoveDirection.Down, All));

    [Fact]
    public void Up_swaps_with_the_card_above() =>
        Assert.Equal(new CardMove(Left, 1), Moves.Step(Board([A, B, C], [], []), C, MoveDirection.Up, All));

    [Theory]
    [InlineData(MoveDirection.Up)]
    [InlineData(MoveDirection.Left)]
    public void Nothing_happens_at_the_top_of_the_first_list(MoveDirection direction) =>
        Assert.Null(Moves.Step(Board([A, B], [], []), A, direction, All));

    [Theory]
    [InlineData(MoveDirection.Down)]
    [InlineData(MoveDirection.Right)]
    public void Nothing_happens_at_the_bottom_of_the_last_list(MoveDirection direction) =>
        Assert.Null(Moves.Step(Board([], [], [A, B]), B, direction, All));

    [Theory]
    [InlineData(MoveDirection.Left, 1)]
    [InlineData(MoveDirection.Right, 0)]
    public void Sideways_keeps_the_row_or_takes_the_end_of_a_shorter_list(MoveDirection direction, int expectedIndex)
    {
        var move = Moves.Step(Board([X], [A, B], []), B, direction, All);

        Assert.Equal(direction == MoveDirection.Left ? Left : Right, move!.ListId);
        Assert.Equal(expectedIndex, move.Index);
    }

    [Fact]
    public void Stepping_past_a_visible_card_lands_next_to_it_not_next_to_a_hidden_one() =>
        // A B h C: down from A lands straight after B.
        Assert.Equal(new CardMove(Left, 1), Moves.Step(Board([A, B, H, C], [], []), A, MoveDirection.Down, NotHidden));

    [Fact]
    public void Sideways_counts_only_visible_cards() =>
        // The second visible row on the right is Y, after the hidden card.
        Assert.Equal(new CardMove(Middle, 2), Moves.Step(Board([A, B], [X, H, Y], []), B, MoveDirection.Right, NotHidden));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 2)] // before C, the second visible card
    [InlineData(2, 3)] // after the last visible card
    [InlineData(9, 3)]
    public void A_place_among_visible_cards_translates_to_a_place_among_all(int visibleIndex, int expected) =>
        Assert.Equal(expected, Moves.IndexAmong([A, H, C], NotHidden, visibleIndex));

    [Fact]
    public void A_list_with_nothing_visible_takes_the_card_at_its_end() =>
        Assert.Equal(1, Moves.IndexAmong([H], NotHidden, 0));

    [Theory]
    [InlineData(-5, new[] { 5, 1, 2, 3 })]
    [InlineData(1, new[] { 1, 5, 2, 3 })]
    [InlineData(99, new[] { 1, 2, 3, 5 })]
    public void Inserting_keeps_the_others_in_order_and_clamps_the_place(int index, int[] expected) =>
        Assert.Equal(expected, Ordering.Insert([1, 2, 3], 5, index));
}

public class DropOnTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), H = Guid.NewGuid();
    private static readonly Guid Left = Guid.NewGuid(), Right = Guid.NewGuid();

    private static CardOrder[] Board(Guid[] left, Guid[] right) => [new(Left, left), new(Right, right)];

    private static bool NotHidden(Guid id) => id != H;

    private static bool All(Guid _) => true;

    [Fact]
    public void Dropped_on_a_card_further_down_the_same_list_it_lands_after_that_card() =>
        Assert.Equal(new CardMove(Left, 1), Moves.DropOn(Board([A, B, C], []), A, Left, B, All));

    [Fact]
    public void Dropped_on_a_card_higher_up_the_same_list_it_lands_before_that_card() =>
        Assert.Equal(new CardMove(Left, 0), Moves.DropOn(Board([A, B, C], []), C, Left, A, All));

    [Fact]
    public void Dropped_on_a_card_in_another_list_it_lands_before_that_card() =>
        Assert.Equal(new CardMove(Right, 1), Moves.DropOn(Board([A], [B, C]), A, Right, C, All));

    [Theory]
    [InlineData(true, 2)]  // another list
    [InlineData(false, 2)] // its own list
    public void Dropped_on_the_list_itself_it_goes_to_the_end(bool otherList, int expected)
    {
        var lists = otherList ? Board([A], [B, C]) : Board([A, B, C], []);

        Assert.Equal(expected, Moves.DropOn(lists, A, otherList ? Right : Left, null, All)!.Index);
    }

    [Fact]
    public void Hidden_cards_stay_where_they_are() =>
        Assert.Equal(new CardMove(Right, 2), Moves.DropOn(Board([A], [B, H, C]), A, Right, C, NotHidden));

    [Fact]
    public void Dropped_on_itself_nothing_happens() =>
        Assert.Null(Moves.DropOn(Board([A, B], []), A, Left, A, All));

    [Fact]
    public void A_drop_on_something_no_longer_there_is_ignored() =>
        Assert.Null(Moves.DropOn(Board([A], [B]), A, Right, C, All));
}

namespace TaskBoard.Rules.Tests;

public class CardOrderTests
{
    [Fact]
    public void The_first_Card_of_a_List_gets_the_first_position() =>
        Assert.Equal(0, CardOrder.Bottom([]));

    [Fact]
    public void The_bottom_is_below_every_Card_whatever_order_they_come_in() =>
        Assert.Equal(3, CardOrder.Bottom([2, 0, 1]));

    [Fact]
    public void Gaps_left_by_Cards_that_went_elsewhere_don_t_matter() =>
        Assert.Equal(8, CardOrder.Bottom([0, 7]));

    [Fact]
    public void A_Card_lands_just_before_the_named_one() =>
        Assert.Equal(['A', 'C', 'B'], CardOrder.Move(['A', 'B', 'C'], 'C', 'B'));

    [Fact]
    public void A_Card_moved_down_lands_before_the_named_one_not_in_its_place() =>
        Assert.Equal(['B', 'A', 'C'], CardOrder.Move(['A', 'B', 'C'], 'A', 'C'));

    [Fact]
    public void With_no_Card_to_land_before_it_goes_to_the_end() =>
        Assert.Equal(['B', 'C', 'A'], CardOrder.Move(['A', 'B', 'C'], 'A', null));

    [Fact]
    public void A_Card_from_another_List_joins_at_the_named_place()
    {
        Assert.Equal(['A', 'X', 'B'], CardOrder.Move(['A', 'B'], 'X', 'B'));
        Assert.Equal(['X'], CardOrder.Move([], 'X', null));
    }

    [Fact]
    public void A_Card_to_land_before_that_is_not_in_the_List_refuses_the_move() =>
        Assert.Null(CardOrder.Move(['A', 'B'], 'A', 'Z'));

    [Fact]
    public void Landing_before_itself_changes_nothing()
    {
        Assert.Equal(['A', 'B', 'C'], CardOrder.Move(['A', 'B', 'C'], 'B', 'B'));
        Assert.Null(CardOrder.Move(['A', 'B'], 'X', 'X'));
    }

    // A filtered Board hides some Cards, here the lower-case ones. A drop names a Card on show, or the end.
    [Fact]
    public void A_Card_dropped_above_one_on_show_lands_just_before_it_below_the_hidden_ones() =>
        Assert.Equal(['A', 'h', 'C', 'B'], CardOrder.Move(['A', 'h', 'B', 'C'], 'C', 'B'));

    [Fact]
    public void A_Card_dropped_at_the_end_goes_below_the_hidden_ones_too() =>
        Assert.Equal(['B', 'h', 'A'], CardOrder.Move(['A', 'B', 'h'], 'A', null));

    [Fact]
    public void A_Card_already_just_before_that_one_or_at_the_bottom_stays_where_it_is()
    {
        Assert.True(CardOrder.IsAlreadyThere(['A', 'B', 'C'], 'A', 'B'));
        Assert.True(CardOrder.IsAlreadyThere(['A', 'B', 'C'], 'C', null));
    }

    [Fact]
    public void A_hidden_Card_in_between_means_the_dropped_one_still_has_to_move()
    {
        Assert.False(CardOrder.IsAlreadyThere(['A', 'h', 'B'], 'A', 'B'));
        Assert.False(CardOrder.IsAlreadyThere(['A', 'B', 'h'], 'B', null));
    }

    [Fact]
    public void A_Card_from_another_List_is_not_there_yet() =>
        Assert.False(CardOrder.IsAlreadyThere(['A', 'B'], 'X', null));
}

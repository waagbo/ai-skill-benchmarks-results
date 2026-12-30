using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class CardPlacementTests
{
    [Fact]
    public void A_Card_put_in_an_empty_List_takes_the_first_position() =>
        Assert.Equal(0, CardPlacement.Bottom([]));

    [Fact]
    public void A_Card_put_in_a_List_goes_below_the_Cards_there() =>
        Assert.Equal(3, CardPlacement.Bottom([0, 1, 2]));

    [Fact]
    public void Gaps_left_by_Cards_that_have_gone_do_not_let_a_new_one_in_above_the_last() =>
        Assert.Equal(8, CardPlacement.Bottom([7, 2]));

    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), New = Guid.NewGuid();

    [Fact]
    public void A_Card_moved_above_another_takes_that_place_and_the_rest_move_down() =>
        Assert.Equal([A, New, B, C], CardPlacement.Place([A, B, C], New, above: B));

    [Fact]
    public void A_Card_moved_up_or_down_its_own_List_is_there_once()
    {
        Assert.Equal([C, A, B], CardPlacement.Place([A, B, C], C, above: A));
        Assert.Equal([B, A, C], CardPlacement.Place([A, B, C], A, above: C));
    }

    [Fact]
    public void A_Card_moved_above_no_Card_goes_to_the_bottom()
    {
        Assert.Equal([B, C, A], CardPlacement.Place([A, B, C], A, above: null));
        Assert.Equal([New], CardPlacement.Place([], New, above: null));
    }

    [Fact]
    public void A_Card_moved_above_one_that_has_left_the_List_goes_to_the_bottom() =>
        Assert.Equal([A, B, New], CardPlacement.Place([A, B], New, above: C));

    [Fact]
    public void A_Card_dragged_down_its_List_takes_the_place_of_the_Card_it_is_dropped_on()
    {
        Assert.Equal(C, CardPlacement.AboveWhenDroppedOn([A, B, C], A, target: B));
        Assert.Null(CardPlacement.AboveWhenDroppedOn([A, B, C], A, target: C));
    }

    [Fact]
    public void A_Card_dragged_up_or_in_from_another_List_lands_just_above_the_Card_it_is_dropped_on()
    {
        Assert.Equal(A, CardPlacement.AboveWhenDroppedOn([A, B, C], C, target: A));
        Assert.Equal(C, CardPlacement.AboveWhenDroppedOn([A, B, C], New, target: C));
    }

    [Fact]
    public void With_a_filter_on_a_dragged_Card_lands_just_above_the_Card_it_is_dropped_on_among_the_hidden_ones()
    {
        // B and D are hidden by the filter, so A, C and New are what the Member sees.
        var d = Guid.NewGuid();
        IReadOnlyList<Guid> list = [A, B, C, d];

        var down = CardPlacement.AboveWhenDroppedOn(list, A, target: C, filtered: true);
        var up = CardPlacement.AboveWhenDroppedOn(list, C, target: A, filtered: true);
        var into = CardPlacement.AboveWhenDroppedOn(list, New, target: C, filtered: true);

        Assert.Equal([B, A, C, d], CardPlacement.Place(list, A, down));
        Assert.Equal([C, A, B, d], CardPlacement.Place(list, C, up));
        Assert.Equal([A, B, New, C, d], CardPlacement.Place(list, New, into));
    }
}

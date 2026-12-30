using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public sealed class DropRulesTests
{
    private static readonly Guid[] Ids = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];
    private static readonly Guid Elsewhere = Guid.NewGuid();

    // Cards a, b, c. Dragging downwards lands after the card pointed at, upwards before it.
    [Theory]
    [InlineData(0, 1, 2)]
    [InlineData(0, 2, null)]
    [InlineData(2, 1, 1)]
    [InlineData(2, 0, 0)]
    public void Within_a_list_the_card_takes_the_place_of_the_one_pointed_at(int dragged, int over, int? before) =>
        Assert.Equal(
            before is { } index ? Ids[index] : (Guid?)null,
            DropRules.Before(Ids, Ids[dragged], Ids[over]));

    [Fact]
    public void Coming_from_another_list_it_goes_before_the_card_pointed_at() =>
        Assert.Equal(Ids[1], DropRules.Before(Ids, Elsewhere, Ids[1]));

    [Theory]
    [InlineData(0, 1, true)]
    [InlineData(0, 0, true)]
    [InlineData(2, null, true)]
    [InlineData(0, 2, false)]
    [InlineData(0, null, false)]
    public void Dropping_a_card_where_it_already_is_moves_nothing(int dragged, int? before, bool stays) =>
        Assert.Equal(stays, DropRules.IsWhereItIs(
            Ids, Ids[dragged], before is { } index ? Ids[index] : null));
}

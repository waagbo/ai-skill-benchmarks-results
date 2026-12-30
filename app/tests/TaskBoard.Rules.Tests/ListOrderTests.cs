namespace TaskBoard.Rules.Tests;

public class ListOrderTests
{
    private static readonly string[] Lists = ["Backlog", "In progress", "Review"];

    [Fact]
    public void Moving_left_swaps_with_the_List_before() =>
        Assert.Equal(["Backlog", "Review", "In progress"], ListOrder.Move(Lists, "Review", ListDirection.Left));

    [Fact]
    public void Moving_right_swaps_with_the_List_after() =>
        Assert.Equal(["In progress", "Backlog", "Review"], ListOrder.Move(Lists, "Backlog", ListDirection.Right));

    [Theory]
    [InlineData("Backlog", ListDirection.Left)]
    [InlineData("Review", ListDirection.Right)]
    public void A_List_at_the_end_stays_where_it_is(string list, ListDirection direction) =>
        Assert.Equal(Lists, ListOrder.Move(Lists, list, direction));
}

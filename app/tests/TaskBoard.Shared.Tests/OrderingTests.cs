using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

public class OrderingTests
{
    [Theory]
    [InlineData('c', 0, "cab")] // Moved towards the front.
    [InlineData('a', 1, "bac")] // Moved towards the back.
    [InlineData('b', 1, "abc")] // Where it is already.
    [InlineData('a', -1, "abc")] // Past the front is the front.
    [InlineData('a', 9, "bca")] // Past the end is the end.
    public void An_item_of_the_order_moves_to_the_place(char item, int index, string expected) =>
        Assert.Equal(expected, new string(Ordering.Place("abc", item, index)));

    [Theory]
    [InlineData(0, "xab")]
    [InlineData(1, "axb")]
    [InlineData(2, "abx")]
    public void An_item_from_elsewhere_is_put_at_the_place(int index, string expected) =>
        Assert.Equal(expected, new string(Ordering.Place("ab", 'x', index)));

    [Theory]
    [InlineData('c', null, "cabd")] // To the top.
    [InlineData('a', 'c', "bcad")] // Down, after a later one.
    [InlineData('d', 'a', "adbc")] // Up, after an earlier one.
    [InlineData('c', 'b', "abcd")] // Where it is already.
    [InlineData('a', 'd', "bcda")] // To the end.
    [InlineData('x', null, "xabcd")] // From elsewhere.
    [InlineData('x', 'b', "abxcd")]
    public void An_item_is_put_after_the_one_named_or_first(char item, char? after, string expected) =>
        Assert.Equal(expected, new string(Ordering.PlaceAfter("abcd", item, after)));

    [Theory]
    [InlineData('a', 'x')] // Not in the order.
    [InlineData('a', 'a')] // After itself is no place.
    public void There_is_no_place_after_what_is_not_there(char item, char after) =>
        Assert.Null(Ordering.PlaceAfter("abcd", item, after));
}

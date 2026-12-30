using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public class OrderingTests
{
    [Theory]
    [InlineData("d", "b", "adbc")]
    [InlineData("a", "d", "bcad")]
    [InlineData("b", null, "acdb")]
    [InlineData("b", "c", "abcd")]
    public void PlaceBefore_moves_an_item_before_another_or_to_the_end(string item, string? before, string expected)
    {
        List<string> items = ["a", "b", "c", "d"];

        Ordering.PlaceBefore(items, item, before);

        Assert.Equal(expected, string.Concat(items));
    }

    [Theory]
    [InlineData("a", 2, "bcad")]
    [InlineData("c", 0, "cabd")]
    [InlineData("b", -5, "bacd")]
    [InlineData("b", 99, "acdb")]
    public void PlaceAt_moves_an_item_and_stays_inside_the_list(string item, int index, string expected)
    {
        List<string> items = ["a", "b", "c", "d"];

        Ordering.PlaceAt(items, item, index);

        Assert.Equal(expected, string.Concat(items));
    }
}

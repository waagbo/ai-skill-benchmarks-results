using TaskBoard.Web.Features;

namespace TaskBoard.UnitTests;

public sealed class OrderingTests
{
    [Theory]
    [InlineData("d", "b", "a d b c")]
    [InlineData("a", "d", "b c a d")]
    [InlineData("b", null, "a c d b")]
    [InlineData("b", "b", "a b c d")]
    public void An_item_lands_before_the_given_one_or_at_the_end(string moved, string? before, string expected)
    {
        var items = new List<string> { "a", "b", "c", "d" };

        Ordering.MoveBefore(items, moved, before);

        Assert.Equal(expected, string.Join(' ', items));
    }

    [Fact]
    public void An_item_from_elsewhere_is_inserted()
    {
        var items = new List<string> { "a", "b" };

        Ordering.MoveBefore(items, "x", "b");

        Assert.Equal(["a", "x", "b"], items);
    }
}

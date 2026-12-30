namespace TaskBoard.Rules.Tests;

public class DescriptionsTests
{
    [Theory]
    [InlineData("")]
    [InlineData("Two lines,\r\nwith a\ttab.")]
    [InlineData("A form feed\f and an escape\u001b.")]
    public void A_description_may_be_empty_and_have_line_breaks(string description) =>
        Assert.Null(Descriptions.Problem(description));

    [Fact]
    public void A_description_holds_at_most_10000_characters()
    {
        Assert.Null(Descriptions.Problem(new string('a', 10_000)));
        Assert.Equal("A description can be at most 10000 characters.", Descriptions.Problem(new string('a', 10_001)));
    }

    [Fact]
    public void A_description_can_t_hold_characters_that_can_t_be_stored() =>
        Assert.Equal("A description can't contain the null character.", Descriptions.Problem("a\0b"));
}

using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class LabelNamesTests
{
    private static readonly string[] OnBoard = ["Design", "Customer care", "Über"];

    [Theory]
    [InlineData("Design", true)]
    [InlineData("design", true)]
    [InlineData("DESIGN", true)]
    [InlineData("  Design ", true)] // Names are kept trimmed, so these would end up the same.
    [InlineData("CUSTOMER CARE", true)]
    [InlineData("über", true)]
    [InlineData("Designs", false)]
    [InlineData("Customercare", false)]
    [InlineData("Uber", false)]
    public void A_name_is_taken_when_a_Label_has_it_ignoring_case(string name, bool taken) =>
        Assert.Equal(taken, LabelNames.IsTaken(name, OnBoard));

    [Fact]
    public void No_name_is_taken_on_a_Board_without_Labels() => Assert.False(LabelNames.IsTaken("Design", []));
}

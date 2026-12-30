using TaskBoard.Rules.Labels;

namespace TaskBoard.UnitTests.Features.Labels;

public class LabelNameTests
{
    [Fact]
    public void A_new_name_is_free() => Assert.False(LabelName.IsTaken("Sales", ["Content", "Design"]));

    [Theory]
    [InlineData("Design")]
    [InlineData("design")]
    [InlineData("  DESIGN ")]
    public void Case_and_surrounding_space_do_not_make_a_name_different(string name) =>
        Assert.True(LabelName.IsTaken(name, ["Content", "Design"]));
}

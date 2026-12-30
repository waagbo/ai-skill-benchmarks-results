using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class TextRulesTests
{
    [Theory]
    [InlineData("  Sprint 1  ", "Sprint 1")]
    [InlineData("x", "x")]
    public void A_required_text_is_trimmed(string input, string expected) =>
        Assert.Equal(expected, TextRules.Required(input, 200));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_required_text_cannot_be_blank(string? input) => Assert.Null(TextRules.Required(input, 200));

    [Fact]
    public void A_required_text_has_a_maximum_length()
    {
        Assert.NotNull(TextRules.Required(new string('a', 200), 200));
        Assert.Null(TextRules.Required(new string('a', 201), 200));
    }

    [Fact]
    public void The_limits_are_those_of_the_spec() => Assert.Equal(
        (200, 5000, 500, 50),
        (Limits.Name, Limits.Description, Limits.ChecklistItem, Limits.LabelName));
}

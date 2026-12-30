using TaskBoard.Web.Domain;

namespace TaskBoard.UnitTests;

public sealed class TextRulesTests
{
    [Theory]
    [InlineData("  Plan  ", 10, "Plan")]
    [InlineData("1234567890", 10, "1234567890")]
    [InlineData("12345678901", 10, null)]
    [InlineData("   ", 10, null)]
    [InlineData(null, 10, null)]
    [InlineData("a\0b", 10, null)] // PostgreSQL cannot store it
    public void Required_text_is_trimmed_and_limited(string? input, int max, string? expected) =>
        Assert.Equal(expected, TextRules.Required(input, max));
}

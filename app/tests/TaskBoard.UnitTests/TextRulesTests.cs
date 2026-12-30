using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class TextRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_required_text_cannot_be_blank(string? value) =>
        Assert.Equal("Board name is required.", TextRules.Required(value, "Board name", 100));

    [Fact]
    public void A_required_text_has_a_maximum_length()
    {
        Assert.Null(TextRules.Required(new string('a', 100), "Board name", 100));
        Assert.Equal("Board name can be at most 100 characters.", TextRules.Required(new string('a', 101), "Board name", 100));
    }

    [Fact]
    public void Surrounding_spaces_do_not_count() => Assert.Null(TextRules.Required("  ab  ", "Name", 2));
}

using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class TextRulesTests
{
    [Fact]
    public void Trims_required_text() =>
        Assert.Equal("Backlog", TextRules.Required("  Backlog  ", TextLimits.ListName));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Refuses_blank_required_text(string? input) =>
        Assert.Null(TextRules.Required(input, TextLimits.ListName));

    [Fact]
    public void Accepts_text_at_the_limit_and_refuses_one_over()
    {
        Assert.NotNull(TextRules.Required(new string('a', TextLimits.CardTitle), TextLimits.CardTitle));
        Assert.Null(TextRules.Required(new string('a', TextLimits.CardTitle + 1), TextLimits.CardTitle));
    }

    [Fact]
    public void Refuses_the_one_character_the_database_cannot_store() =>
        Assert.Null(TextRules.Required("a\0b", TextLimits.ListName));
}

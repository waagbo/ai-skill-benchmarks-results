using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public sealed class NamesTests
{
    [Theory]
    [InlineData("Roadmap", "Roadmap")]
    [InlineData("  Roadmap  ", "Roadmap")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void A_name_is_trimmed_and_must_not_be_empty(string? input, string? expected) =>
        Assert.Equal(expected, TextRules.Clean(input, max: 100));

    [Fact]
    public void A_name_with_a_character_the_database_cannot_hold_is_rejected() =>
        Assert.Null(TextRules.Clean("a\0b", max: 100));

    [Fact]
    public void A_name_longer_than_the_limit_is_rejected()
    {
        Assert.NotNull(TextRules.Clean(new string('a', 100), max: 100));
        Assert.Null(TextRules.Clean(new string('a', 101), max: 100));
    }
}

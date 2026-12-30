namespace TaskBoard.Rules.Tests;

public class NameRulesTests
{
    [Theory]
    [InlineData("Backlog")]
    [InlineData("  padded  ")]
    public void A_name_with_text_is_accepted(string name) => Assert.True(NameRules.IsValid(name));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void An_empty_or_blank_name_is_refused(string? name) => Assert.False(NameRules.IsValid(name));
}

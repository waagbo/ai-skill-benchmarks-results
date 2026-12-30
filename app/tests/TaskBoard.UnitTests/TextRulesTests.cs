using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class TextRulesTests
{
    private static readonly Dictionary<string, Func<string?, string?>> Checks = new()
    {
        ["The board name"] = TextRules.CheckBoardName,
        ["The list name"] = TextRules.CheckListName,
        ["The label name"] = TextRules.CheckLabelName,
        ["The card title"] = TextRules.CheckCardTitle,
        ["A checklist item"] = TextRules.CheckChecklistItem,
    };

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void A_name_cannot_be_empty_or_only_spaces(string? value)
    {
        Assert.Equal("The card title cannot be empty.", TextRules.CheckCardTitle(value));
    }

    [Theory]
    [InlineData("The board name", 100)]
    [InlineData("The list name", 100)]
    [InlineData("The label name", 50)]
    [InlineData("The card title", 200)]
    [InlineData("A checklist item", 200)]
    public void A_name_takes_as_many_characters_as_its_limit_not_counting_outer_spaces(string what, int limit)
    {
        var check = Checks[what];

        Assert.Null(check("  " + new string('a', limit) + "  "));
        Assert.Equal($"{what} has up to {limit} characters.", check(new string('a', limit + 1)));
    }

    [Fact]
    public void A_description_may_be_empty_and_has_up_to_10000_characters()
    {
        Assert.Null(TextRules.CheckDescription(""));
        Assert.Null(TextRules.CheckDescription(new string('a', 10_000)));
        Assert.Equal(
            "The description has up to 10,000 characters.",
            TextRules.CheckDescription(new string('a', 10_001)));
    }

    [Fact]
    public void The_character_that_the_database_cannot_hold_is_refused()
    {
        Assert.NotNull(TextRules.CheckListName("a\0b"));
        Assert.NotNull(TextRules.CheckDescription("a\0b"));
    }

    [Theory]
    [InlineData("Fine", null)]
    [InlineData("  \n ", "A comment cannot be empty.")]
    [InlineData(null, "A comment cannot be empty.")]
    [InlineData("a\0b", "A comment contains a character that cannot be saved.")]
    public void A_comment_needs_text(string? text, string? problem) =>
        Assert.Equal(problem, TextRules.CheckComment(text));

    [Fact]
    public void A_comment_has_up_to_2000_characters()
    {
        Assert.Null(TextRules.CheckComment(new string('x', 2000)));
        Assert.Equal("A comment has up to 2,000 characters.", TextRules.CheckComment(new string('x', 2001)));
    }
}

using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

public class TextRuleTests
{
    [Theory]
    [InlineData(null, TextProblem.Blank)]
    [InlineData("", TextProblem.Blank)]
    [InlineData(" \t ", TextProblem.Blank)]
    [InlineData("abcde", TextProblem.None)]
    [InlineData("  abcde  ", TextProblem.None)] // The space around a name is not part of it.
    [InlineData("abcdef", TextProblem.TooLong)]
    [InlineData("🙂🙂🙂🙂🙂", TextProblem.None)] // A character, not the two units C# stores it in.
    [InlineData("🙂🙂🙂🙂🙂🙂", TextProblem.TooLong)]
    [InlineData("a\0b", TextProblem.Unstorable)] // PostgreSQL holds no NUL.
    public void A_name_is_checked_against_the_longest_allowed(string? name, TextProblem expected) =>
        Assert.Equal(expected, TextRule.Check(name, maxLength: 5));

    [Theory]
    [InlineData(null, TextProblem.None)]
    [InlineData("", TextProblem.None)] // Longer text may be blank.
    [InlineData("  a  ", TextProblem.None)]
    [InlineData("  ab  ", TextProblem.TooLong)] // Stored as typed, so its space counts.
    [InlineData("a\nb\nc", TextProblem.None)]
    [InlineData("🙂🙂🙂🙂🙂", TextProblem.None)]
    [InlineData("🙂🙂🙂🙂🙂🙂", TextProblem.TooLong)]
    [InlineData("a\0b", TextProblem.Unstorable)]
    public void Longer_text_is_checked_as_it_is_typed(string? text, TextProblem expected) =>
        Assert.Equal(expected, TextRule.CheckText(text, maxLength: 5));
}

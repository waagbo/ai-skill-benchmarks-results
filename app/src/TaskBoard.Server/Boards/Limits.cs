using TaskBoard.Shared.Rules;
using static TaskBoard.Server.Boards.Answers;

namespace TaskBoard.Server.Boards;

/// <summary>The longest that typed text may be: the settings of the section "Limits".</summary>
public sealed class Limits
{
    public const string Section = "Limits";

    /// <summary>For the name of a board, list or label, the title of a card and the text of a checklist item.</summary>
    public int NameLength { get; set; } = 200;

    /// <summary>For the description of a card.</summary>
    public int DescriptionLength { get; set; } = 10_000;

    /// <summary>
    /// Checks a name or title: gives it as it is to be stored, in <paramref name="trimmed"/>, or returns the
    /// answer that refuses it.
    /// </summary>
    /// <param name="what">What the user calls the text: "name", "title".</param>
    public IResult? Accept(string? text, string what, out string trimmed)
    {
        trimmed = text?.Trim() ?? "";
        return TextRule.Check(trimmed, NameLength) switch
        {
            TextProblem.Blank => Refusal($"Enter a {what}."),
            TextProblem.TooLong => Refusal($"A {what} can have at most {NameLength} characters."),
            TextProblem.Unstorable => Refusal($"The {what} has a character that cannot be stored."),
            _ => null,
        };
    }

    /// <summary>Returns the answer that refuses a description, or null. It may be blank.</summary>
    public IResult? AcceptDescription(string description) =>
        TextRule.CheckText(description, DescriptionLength) switch
        {
            TextProblem.TooLong => Refusal($"A description can have at most {DescriptionLength} characters."),
            TextProblem.Unstorable => Refusal("The description has a character that cannot be stored."),
            _ => null,
        };
}

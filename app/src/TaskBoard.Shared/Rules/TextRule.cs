namespace TaskBoard.Shared.Rules;

public enum TextProblem
{
    None,
    Blank,
    TooLong,

    /// <summary>It has a character that cannot be stored.</summary>
    Unstorable,
}

/// <summary>What typed text must be. The space around a name or title is not part of it: store it trimmed.</summary>
public static class TextRule
{
    public static TextProblem Check(string? name, int maxLength)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            return TextProblem.Blank;
        }

        return CheckText(trimmed, maxLength);
    }

    /// <summary>What longer text, such as a description, must be. It may be blank, and is stored as typed.</summary>
    public static TextProblem CheckText(string? text, int maxLength)
    {
        if (text is null)
        {
            return TextProblem.None;
        }

        if (text.Contains('\0'))
        {
            return TextProblem.Unstorable;
        }

        // Characters as a person counts them, near enough, and as PostgreSQL does: not C#'s units.
        return text.EnumerateRunes().Count() > maxLength ? TextProblem.TooLong : TextProblem.None;
    }
}

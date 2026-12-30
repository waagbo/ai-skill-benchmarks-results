namespace TaskBoard.Web.Domain;

public static class TextRules
{
    /// <summary>The trimmed text, or null if it is empty, too long or cannot be stored.</summary>
    public static string? Required(string? input, int maxLength)
    {
        var text = input?.Trim();
        return text is { Length: > 0 } && text.Length <= maxLength && !text.Contains('\0') ? text : null;
    }

    /// <summary>Text that may be empty, with plain line breaks; null if too long or not storable.</summary>
    public static string? Optional(string? input, int maxLength)
    {
        var text = input?.ReplaceLineEndings("\n");
        return text is not null && text.Length <= maxLength && !text.Contains('\0') ? text : null;
    }
}

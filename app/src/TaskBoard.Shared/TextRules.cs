namespace TaskBoard.Shared;

public static class TextLimits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int LabelName = 50;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int ChecklistItem = 200;
    public const int ChecklistItems = 100;
}

public static class TextRules
{
    /// <summary>The trimmed text, or null when it is blank or longer than <paramref name="maxLength"/>.</summary>
    public static string? Required(string? text, int maxLength)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.Length > maxLength || !IsStorable(trimmed) ? null : trimmed;
    }

    /// <summary>PostgreSQL cannot store the NUL character in text.</summary>
    public static bool IsStorable(string text) => !text.Contains('\0');

    /// <summary>
    /// Whether an address can be searched for. Identity normalises it first, which throws on text that is not
    /// valid Unicode.
    /// </summary>
    public static bool CanBeLookedUp(string email)
    {
        try
        {
            return IsStorable(email.Normalize());
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}

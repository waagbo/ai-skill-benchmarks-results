namespace TaskBoard.Shared;

public static class TextRules
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int ChecklistItem = 200;
    public const int LabelName = 50;

    /// <summary>PostgreSQL text cannot hold the null character.</summary>
    public static bool IsStorable(string? value) => value?.Contains('\0') != true;

    /// <summary>Returns what is wrong with a required text, or null when it is fine.</summary>
    public static string? Required(string? value, string field, int maximum)
    {
        if (!IsStorable(value))
        {
            return $"{field} contains a character that cannot be stored.";
        }

        var text = value?.Trim() ?? "";
        if (text.Length == 0)
        {
            return $"{field} is required.";
        }

        return text.Length > maximum ? $"{field} can be at most {maximum} characters." : null;
    }
}

namespace TaskBoard.Shared;

public static class Limits
{
    public const int Name = 200;
    public const int Description = 5000;
    public const int ChecklistItem = 500;
    public const int LabelName = 50;
}

public static class TextRules
{
    /// <returns>The trimmed text, or null when it is blank or too long.</returns>
    public static string? Required(string? text, int maxLength) =>
        text?.Trim() is { Length: > 0 } trimmed && trimmed.Length <= maxLength ? trimmed : null;
}

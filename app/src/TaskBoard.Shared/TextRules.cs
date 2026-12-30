using System.Globalization;

namespace TaskBoard.Shared;

/// <summary>
/// The rules for typed text. The client says what is wrong before it sends, and the server refuses what breaks them.
/// Each check returns null when the text is fine, else the message to show.
/// </summary>
public static class TextRules
{
    public static string? CheckBoardName(string? value) => CheckName(value, "The board name", Limits.BoardName);

    public static string? CheckListName(string? value) => CheckName(value, "The list name", Limits.ListName);

    public static string? CheckLabelName(string? value) => CheckName(value, "The label name", Limits.LabelName);

    public static string? CheckCardTitle(string? value) => CheckName(value, "The card title", Limits.CardTitle);

    public static string? CheckChecklistItem(string? value) =>
        CheckName(value, "A checklist item", Limits.ChecklistItem);

    public static string? CheckComment(string? value) => CheckName(value, "A comment", Limits.Comment);

    /// <summary>For names, titles, checklist items and comments. They are stored without outer spaces.</summary>
    private static string? CheckName(string? value, string what, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return $"{what} cannot be empty.";
        }

        return Check(value.Trim(), what, max);
    }

    public static string? CheckDescription(string? value) =>
        Check(value ?? "", "The description", Limits.Description);

    private static string? Check(string value, string what, int max)
    {
        if (value.Length > max)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{what} has up to {max:N0} characters.");
        }

        return CanBeStored(value) ? null : $"{what} contains a character that cannot be saved.";
    }

    /// <summary>PostgreSQL cannot store the character NUL, and fails a query that asks for it.</summary>
    public static bool CanBeStored(string value) => !value.Contains('\0');
}

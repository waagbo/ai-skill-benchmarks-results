using TaskBoard.Shared.Contracts;

namespace TaskBoard.Shared.Rules;

/// <summary>A field of the card dialog that is typed into.</summary>
public enum TypedField
{
    Title,
    Description,
    ChecklistItem,
    DueDate,
}

/// <summary>What was typed into one field.</summary>
public sealed record TypedText(TypedField Field, string Text);

/// <summary>What the User has typed into the card dialog that the Card does not have: what would be lost.</summary>
public static class UnsavedText
{
    /// <param name="saved">The Card that the draft was made from.</param>
    public static IReadOnlyList<TypedText> Of(CardDto saved, SaveCardRequest draft) =>
    [
        .. Typed(TypedField.Title, saved.Title, draft.Title),
        .. Typed(TypedField.Description, saved.Description, draft.Description),
        .. draft.Checklist.SelectMany(item => Typed(
            TypedField.ChecklistItem, saved.Checklist.FirstOrDefault(was => was.Id == item.Id)?.Text, item.Text)),
        .. Typed(TypedField.DueDate, Written(saved.DueDate), Written(draft.DueDate)),
    ];

    // As the card dialog shows a date to who may only read. A date that was cleared is nothing typed.
    private static string Written(DateOnly? date) => date is { } day ? DueDateText.Of(day) : "";

    private static IEnumerable<TypedText> Typed(TypedField field, string? saved, string now) =>
        now != saved && !string.IsNullOrWhiteSpace(now) ? [new(field, now)] : [];
}

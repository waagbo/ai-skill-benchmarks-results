using TaskBoard.Shared.Contracts;

namespace TaskBoard.Shared;

public static class CardValidation
{
    /// <summary>Line breaks as one character, however the browser sent them.</summary>
    public static string NormalizeLines(string? text) => (text ?? "").ReplaceLineEndings("\n");

    /// <returns>Messages by field; empty when the card may be saved.</returns>
    public static Dictionary<string, string[]> Check(SaveCardRequest card)
    {
        var errors = new Dictionary<string, string[]>();
        if (TextRules.Required(card.Title, Limits.Name) is null)
            errors[nameof(card.Title)] = [$"Enter a title of at most {Limits.Name} characters."];
        if (NormalizeLines(card.Description).Length > Limits.Description)
            errors[nameof(card.Description)] = [$"The description can be at most {Limits.Description} characters."];
        if (card.Checklist is null || card.Checklist.Any(i => TextRules.Required(i.Text, Limits.ChecklistItem) is null))
            errors[nameof(card.Checklist)] = [$"Every checklist item needs a text of at most {Limits.ChecklistItem} characters."];
        return errors;
    }
}

using TaskBoard.Contracts;

namespace TaskBoard.Web.Domain;

public static class ChecklistRules
{
    /// <summary>The items with trimmed text, or null if the checklist as a whole is not usable.</summary>
    public static ChecklistItemDto[]? Clean(ChecklistItemDto[]? items)
    {
        if (items is null || items.Length > Limits.ChecklistItems || items.Any(i => i is null)
            || items.Where(i => i.Id is not null).GroupBy(i => i.Id).Any(g => g.Count() > 1))
        {
            return null;
        }

        var cleaned = items.Select(i => (Item: i, Text: TextRules.Required(i.Text, Limits.ChecklistItem))).ToList();
        return cleaned.Any(c => c.Text is null) ? null : [.. cleaned.Select(c => c.Item with { Text = c.Text! })];
    }
}

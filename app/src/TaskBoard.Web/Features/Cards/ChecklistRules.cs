using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

public static class ChecklistRules
{
    /// <summary>Makes the card's checklist match the saved one, or changes nothing.</summary>
    /// <returns>Why the checklist was refused, or null when it was applied.</returns>
    public static string? Apply(Card card, IReadOnlyList<ChecklistItemInput> wanted)
    {
        if (wanted.Count > Limits.ItemsPerChecklist)
        {
            return $"A checklist has at most {Limits.ItemsPerChecklist} items.";
        }

        var existing = card.Checklist.ToDictionary(i => i.Id);
        var texts = wanted.Select(i => TextRules.Clean(i?.Text, Limits.ChecklistItem)).ToList();

        if (texts.Contains(null))
        {
            return $"A checklist item has 1 to {Limits.ChecklistItem} characters.";
        }

        var ids = wanted.Select(i => i.Id).OfType<Guid>().ToList();
        if (ids.Count != ids.Distinct().Count() || ids.Any(id => !existing.ContainsKey(id)))
        {
            return "The checklist does not match this card. Reload and try again.";
        }

        card.Checklist.RemoveAll(i => !ids.Contains(i.Id));
        for (var position = 0; position < wanted.Count; position++)
        {
            var item = wanted[position].Id is { } id ? existing[id] : null;
            if (item is null)
            {
                item = new ChecklistItem { CardId = card.Id, Text = texts[position]! };
                card.Checklist.Add(item);
            }

            item.Text = texts[position]!;
            item.Done = wanted[position].Done;
            item.Position = position;
        }

        return null;
    }
}

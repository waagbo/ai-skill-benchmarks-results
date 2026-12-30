using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;
using TaskBoard.Web.Data.Entities;

namespace TaskBoard.Web.Features.Cards;

/// <summary>The Checklist part of saving the Card dialog.</summary>
internal static class ChecklistUpdate
{
    /// <summary>
    /// Changes the Card's loaded Checklist by difference, so that only real changes are seen as changes.
    /// Returns why the request is refused, or null. A refused request must not be saved.
    /// </summary>
    public static string? Apply(Card card, IReadOnlyList<SaveChecklistItem>? items)
    {
        if (items is null)
        {
            return "The checklist is missing.";
        }

        var unlisted = card.Checklist.ToDictionary(i => i.Id);
        for (var position = 0; position < items.Count; position++)
        {
            var requested = items[position];
            if (!Names.TryNormalize(requested?.Text, Limits.ChecklistItemText, out var text))
            {
                return $"A checklist item needs a text of at most {Limits.ChecklistItemText} characters.";
            }

            ChecklistItem item;
            if (requested!.Id is not { } id)
            {
                item = new ChecklistItem { Text = text };
                card.Checklist.Add(item);
            }
            else if (!unlisted.Remove(id, out item!))
            {
                return "A checklist item is not on this card, or is listed twice.";
            }

            item.Text = text;
            item.IsDone = requested.IsDone;
            item.Position = position;
        }

        foreach (var removed in unlisted.Values)
        {
            card.Checklist.Remove(removed);
        }

        return null;
    }
}

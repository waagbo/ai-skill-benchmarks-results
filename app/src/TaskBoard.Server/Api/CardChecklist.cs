using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Api;

/// <summary>The Checklist's part of saving the card dialog.</summary>
internal static class CardChecklist
{
    /// <summary>Whether each of them can be an item. A list's elements are not checked for null on the way in.</summary>
    public static bool AreItems(IReadOnlyList<ChecklistItemDraft?> wanted) =>
        wanted.All(item => item?.Text.Trim().Length is > 0 and <= ChecklistItemDraft.TextMaxLength);

    /// <summary>
    /// Makes the Card's Checklist match the dialog's, on tracked entities only, so that it is written with the rest
    /// of the save. An item left out is marked as removed. False when the dialog names an item that the Card does
    /// not have. The Card's items, removed ones too, must have been read with it.
    /// </summary>
    public static bool Apply(AppDbContext db, Card card, IReadOnlyList<ChecklistItemDraft> wanted)
    {
        var items = card.Checklist;
        var current = items.Where(i => i.RemovedAt is null).ToDictionary(i => i.Id);
        var next = items.Count == 0 ? 0 : items.Max(i => i.Position) + 1;

        foreach (var draft in wanted)
        {
            var text = draft.Text.Trim();
            if (draft.Id is not { } id)
                db.ChecklistItems.Add(
                    new ChecklistItem { CardId = card.Id, Text = text, Done = draft.Done, Position = next++ });
            else if (current.Remove(id, out var item))
                (item.Text, item.Done) = (text, draft.Done);
            else
                return false;
        }

        foreach (var leftOut in current.Values)
            leftOut.RemovedAt = DateTimeOffset.UtcNow;

        return true;
    }
}

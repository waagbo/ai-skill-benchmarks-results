using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Cards;
using TaskBoard.Rules;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Cards;

internal static class SaveChecklist
{
    /// <summary>
    /// Brings the card's checklist in line with <paramref name="wanted"/>, without storing it yet. False, with
    /// nothing changed, if an item has no text or names an item the card does not have.
    /// </summary>
    public static async Task<bool> TryChangeChecklistAsync(
        this AppDbContext db, Guid cardId, List<ChecklistItemDraft>? wanted, CancellationToken cancel)
    {
        if (wanted is null || wanted.Any(draft => !NameRules.IsValid(draft?.Text)))
        {
            return false;
        }

        var stored = await db.ChecklistItems.Where(item => item.CardId == cardId).ToListAsync(cancel);
        var shown = stored.Where(item => !item.IsRemoved).ToDictionary(item => item.Id);

        var ids = wanted.Where(draft => draft.Id is not null).Select(draft => draft.Id!.Value).ToList();
        var kept = ids.ToHashSet();
        if (kept.Count != ids.Count || !kept.All(shown.ContainsKey))
        {
            return false;
        }

        foreach (var item in shown.Values.Where(item => !kept.Contains(item.Id)))
        {
            item.IsRemoved = true; // Never deleted (ADR 0001).
        }

        var bottom = stored.Select(item => item.Position).DefaultIfEmpty(-1).Max();
        foreach (var draft in wanted)
        {
            if (draft.Id is { } id)
            {
                shown[id].Text = draft.Text.Trim();
                shown[id].IsTicked = draft.IsTicked;
            }
            else
            {
                db.ChecklistItems.Add(new ChecklistItem
                {
                    CardId = cardId,
                    Text = draft.Text.Trim(),
                    IsTicked = draft.IsTicked,
                    Position = ++bottom,
                });
            }
        }

        return true;
    }
}

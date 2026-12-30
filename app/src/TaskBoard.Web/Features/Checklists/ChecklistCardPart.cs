using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Rules;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Checklists;

public sealed class ChecklistCardPart(AppDbContext database) : ICardPart
{
    public async Task ReadAsync(IReadOnlyList<CardData> cards, CancellationToken cancellationToken)
    {
        var cardIds = cards.Select(card => card.Id).ToList();
        var items = (await database.ChecklistItems.AsNoTracking()
                .Where(item => cardIds.Contains(item.CardId))
                .OrderBy(item => item.Position).ThenBy(item => item.Id)
                .ToListAsync(cancellationToken))
            .ToLookup(item => item.CardId);
        foreach (var card in cards)
        {
            card.Checklist = items[card.Id]
                .Select(item => new ChecklistItemData { Id = item.Id, Text = item.Text, Ticked = item.Ticked })
                .ToList();
        }
    }

    public async Task<IResult?> SaveAsync(Guid boardId, Card card, CardData draft, CancellationToken cancellationToken)
    {
        if (Problem(draft.Checklist) is { } problem)
        {
            return Problems.Invalid(problem);
        }

        // Whatever is still here at the end was left out of the draft, and is removed.
        var stored = await database.ChecklistItems
            .Where(item => item.CardId == card.Id)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        foreach (var (position, sent) in draft.Checklist.Index())
        {
            ChecklistItem? item;
            if (sent.Id is not { } id)
            {
                item = new ChecklistItem { CardId = card.Id, Text = "" };
                database.ChecklistItems.Add(item);
            }
            else if (!stored.Remove(id, out item))
            {
                // Not an item of this Card, or one that the draft names twice.
                return Problems.NotFound();
            }

            item.Text = sent.Text.Trim();
            item.Ticked = sent.Ticked;
            item.Position = position;
        }

        database.ChecklistItems.RemoveRange(stored.Values);
        return null;
    }

    // The list and its items may be null: they come from the client's JSON.
    private static string? Problem(List<ChecklistItemData>? items) =>
        items is null || items.Contains(null!)
            ? "The Checklist can't be read."
            : items.Select(item => Names.Problem(item.Text, "checklist item")).FirstOrDefault(problem => problem is not null);
}

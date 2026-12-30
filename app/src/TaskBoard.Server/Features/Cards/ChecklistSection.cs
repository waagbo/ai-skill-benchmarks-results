using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

public class ChecklistSection : ICardSection
{
    public async Task ReadAsync(AppDbContext db, Card card, CardFields fields) =>
        fields.Checklist = await db.Set<ChecklistItem>()
            .Where(i => i.CardId == card.Id)
            .OrderBy(i => i.Position)
            .Select(i => new ChecklistItemFields { Text = i.Text, Done = i.Done })
            .ToListAsync();

    public async Task<CardError?> SaveAsync(AppDbContext db, Guid boardId, Card card, CardFields fields)
    {
        var wanted = fields.Checklist ?? [];
        var stored = await db.Set<ChecklistItem>().Where(i => i.CardId == card.Id).OrderBy(i => i.Position).ToListAsync();

        if (wanted.Any(i => (i?.Text ?? "").Trim().Length is 0 or > ChecklistItemFields.MaxLength))
            return new("checklist",
                $"Give every checklist item a text of at most {ChecklistItemFields.MaxLength} characters, or remove it.");

        // An item has no identity of its own, only its place: rows are reused from the top.
        for (var position = 0; position < wanted.Count; position++)
        {
            var (text, done) = (wanted[position].Text.Trim(), wanted[position].Done);
            if (position < stored.Count)
                (stored[position].Text, stored[position].Done) = (text, done);
            else
                db.Add(new ChecklistItem { CardId = card.Id, Position = position, Text = text, Done = done });
        }

        db.RemoveRange(stored.Skip(wanted.Count));
        return null;
    }
}

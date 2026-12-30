using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class BoardCards
{
    /// <summary>The cards on a board with everything on them, by list and from top to bottom.</summary>
    public static async Task<ILookup<Guid, CardDto>> LoadAsync(AppDbContext db, Guid boardId, CancellationToken cancel)
    {
        var cards = db.Cards.Where(c => c.BoardId == boardId && c.RemovedAt == null);
        var labels = (await db.CardLabels
                .Join(cards, l => l.CardId, c => c.Id, (link, _) => link)
                .Join(db.Labels, link => link.LabelId, label => label.Id, (link, label) => new { link.CardId, label.Id, label.NormalizedName })
                .ToListAsync(cancel))
            .OrderBy(l => l.NormalizedName, StringComparer.Ordinal).ToLookup(l => l.CardId, l => l.Id);
        var assignees = (await db.Assignees
                .Join(cards, a => a.CardId, c => c.Id, (link, _) => link)
                .Join(db.Users, link => link.UserId, user => user.Id, (link, user) => new { link.CardId, user.Id, user.Name })
                .ToListAsync(cancel))
            .OrderBy(a => a.Name, StringComparer.Ordinal).ThenBy(a => a.Id).ToLookup(a => a.CardId, a => a.Id);
        var items = (await db.ChecklistItems.Where(i => i.RemovedAt == null)
                .Join(cards, i => i.CardId, c => c.Id, (item, _) => item)
                .ToListAsync(cancel))
            .OrderBy(i => i.Position).ToLookup(i => i.CardId, i => new ChecklistItemDto(i.Id, i.Text, i.Done));

        return (await cards.OrderBy(c => c.Position).ToListAsync(cancel)).ToLookup(
            c => c.ListId,
            c => new CardDto(c.Id, c.Title, c.Description, c.DueDate, [.. labels[c.Id]], [.. assignees[c.Id]], [.. items[c.Id]], c.Version));
    }
}

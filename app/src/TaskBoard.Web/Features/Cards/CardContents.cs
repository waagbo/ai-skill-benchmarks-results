using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

/// <summary>Applies the labels, assignees and checklist of a save.</summary>
public static class CardContents
{
    private const int ItemLength = 200;

    /// <summary>Returns a refusal, and then nothing must be saved.</summary>
    public static async Task<IResult?> ApplyAsync(
        AppDbContext db, Guid boardId, Card card, SaveCardRequest request, CancellationToken ct)
    {
        await db.Entry(card).Collection(c => c.Labels).LoadAsync(ct);
        await db.Entry(card).Collection(c => c.Assignees).LoadAsync(ct);
        await db.Entry(card).Collection(c => c.Checklist).LoadAsync(ct);

        var labelIds = (request.LabelIds ?? []).Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id), ct) != labelIds.Count)
            return Refuse.Invalid("That label is not on this board.");

        var assigneeIds = (request.AssigneeIds ?? []).Distinct().ToList();
        if (await db.BoardMembers.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId), ct) != assigneeIds.Count)
            return Refuse.Invalid("Only members of the board can be assigned.");

        // What stays keeps its place; what is new goes after it.
        db.RemoveRange(card.Labels.Where(l => !labelIds.Contains(l.LabelId)));
        var position = card.Labels.Select(l => l.Position + 1).DefaultIfEmpty().Max();
        foreach (var id in labelIds.Where(id => card.Labels.All(l => l.LabelId != id)).ToList())
            db.Add(new CardLabel { CardId = card.Id, LabelId = id, Position = position++ });

        db.RemoveRange(card.Assignees.Where(a => !assigneeIds.Contains(a.UserId)));
        position = card.Assignees.Select(a => a.Position + 1).DefaultIfEmpty().Max();
        foreach (var id in assigneeIds.Where(id => card.Assignees.All(a => a.UserId != id)).ToList())
            db.Add(new CardAssignee { CardId = card.Id, UserId = id, Position = position++ });

        return ApplyChecklist(db, card, request.Checklist ?? []);
    }

    private static IResult? ApplyChecklist(AppDbContext db, Card card, IReadOnlyList<SaveChecklistItem> wanted)
    {
        var current = card.Checklist.Where(i => i.RemovedAt is null).ToDictionary(i => i.Id);
        var position = card.Checklist.Select(i => i.Position + 1).DefaultIfEmpty().Max();
        var kept = new HashSet<Guid>();

        foreach (var item in wanted)
        {
            if (!Text.TryClean(item.Text, ItemLength, out var text))
                return Refuse.Invalid("A checklist item needs 1 to 200 characters.");

            if (item.Id is not { } id)
            {
                db.Add(new ChecklistItem { Id = Guid.CreateVersion7(), CardId = card.Id, Text = text, Done = item.Done, Position = position++ });
            }
            else if (current.TryGetValue(id, out var existing) && kept.Add(id))
            {
                (existing.Text, existing.Done) = (text, item.Done);
            }
            else
            {
                return Refuse.Invalid("That checklist item is not on this card.");
            }
        }

        foreach (var removed in current.Values.Where(i => !kept.Contains(i.Id)))
            removed.RemovedAt = DateTimeOffset.UtcNow;
        return null;
    }
}

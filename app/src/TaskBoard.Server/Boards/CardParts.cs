using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Api;
using static TaskBoard.Server.Boards.Answers;

namespace TaskBoard.Server.Boards;

/// <summary>
/// The labels, checklist and assignees of a card that is saved. All of it runs inside the change of the
/// board's, on a card loaded with <see cref="BoardQueries.WithParts"/>, and <see cref="RefuseAsync"/> comes
/// before <see cref="Apply"/>: whatever the change has touched is stored, so nothing is touched before the
/// whole card is accepted.
/// </summary>
public static class CardParts
{
    /// <summary>Why the save names something that it may not, or null.</summary>
    /// <param name="asked">In the form of <see cref="CardContent.Stored"/>.</param>
    public static async Task<IResult?> RefuseAsync(
        AppDbContext db, Guid boardId, Card card, CardContent asked, IReadOnlySet<Guid> members,
        CancellationToken cancel)
    {
        // Who is assigned already and no longer a member is hidden, and a dialog opened before may name them.
        if (asked.AssigneeIds!.Any(id => !members.Contains(id) && card.Assignees.All(a => a.UserId != id)))
        {
            return Refusal("Only members of the board can be assigned.");
        }

        var newLabels = asked.LabelIds!.Where(id => card.Labels.All(l => l.LabelId != id)).ToArray();
        if (newLabels.Length > 0
            && await db.Labels.CountAsync(l => l.BoardId == boardId && newLabels.Contains(l.Id), cancel)
                != newLabels.Length)
        {
            return Refusal("This label is not on the board.");
        }

        // An item is one of this card's that is not removed, or new: an id that no card has had.
        var ids = asked.Checklist!.Select(item => item.Id).ToArray();
        var newItems = ids.Where(id => card.Checklist.All(i => i.Id != id)).ToArray();
        if (ids.Contains(Guid.Empty)
            || ids.Distinct().Count() != ids.Length
            || newItems.Length > 0 && await db.ChecklistItems.AnyAsync(i => newItems.Contains(i.Id), cancel))
        {
            return Refusal("A checklist item is not on this card.");
        }

        return null;
    }

    /// <summary>
    /// Makes the card's parts what was asked. A label or assignee that is taken off leaves no trace: it is a
    /// link to a label or user that stays. A removed checklist item is archived (ADR 0002).
    /// </summary>
    public static void Apply(AppDbContext db, Card card, CardContent asked, IReadOnlySet<Guid> members)
    {
        var labels = card.Labels.ToDictionary(label => label.LabelId);
        db.CardLabels.RemoveRange(labels.Values.Where(label => !asked.LabelIds!.Contains(label.LabelId)));
        foreach (var (position, labelId) in asked.LabelIds!.Index())
        {
            if (labels.TryGetValue(labelId, out var label))
            {
                label.Position = position;
            }
            else
            {
                db.CardLabels.Add(new CardLabel { CardId = card.Id, LabelId = labelId, Position = position });
            }
        }

        var items = card.Checklist.ToDictionary(item => item.Id);
        var kept = asked.Checklist!.Select(item => item.Id).ToHashSet();
        foreach (var removed in items.Values.Where(item => !kept.Contains(item.Id)))
        {
            removed.ArchivedAt = DateTimeOffset.UtcNow;
        }

        foreach (var (position, line) in asked.Checklist!.Index())
        {
            if (items.TryGetValue(line.Id, out var item))
            {
                (item.Text, item.Done, item.Position) = (line.Text!, line.Done, position);
            }
            else
            {
                db.ChecklistItems.Add(new ChecklistItem
                {
                    Id = line.Id, CardId = card.Id, Text = line.Text!, Done = line.Done, Position = position,
                });
            }
        }

        // Only members can be taken off: the hidden assignment of someone who no longer is one stays.
        var assigned = card.Assignees.Select(a => a.UserId).ToHashSet();
        db.CardAssignees.RemoveRange(card.Assignees.Where(
            a => members.Contains(a.UserId) && !asked.AssigneeIds!.Contains(a.UserId)));
        db.CardAssignees.AddRange(asked.AssigneeIds!
            .Where(id => !assigned.Contains(id))
            .Select(id => new CardAssignee { CardId = card.Id, UserId = id }));
    }
}

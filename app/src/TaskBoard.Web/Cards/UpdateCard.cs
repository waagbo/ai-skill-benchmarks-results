using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Cards;

internal static class UpdateCard
{
    public static async Task<Results<Ok<CardDto>, NotFound, ProblemHttpResult>> HandleAsync(
        Guid boardId, Guid cardId, UpdateCardRequest request,
        ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();

        if (TextRules.Required(request.Title, TextLimits.CardTitle) is not { } title)
            return Problems.Invalid($"A card needs a title of at most {TextLimits.CardTitle} characters.");
        var description = (request.Description ?? "").ReplaceLineEndings("\n");
        if (description.Length > TextLimits.Description || !TextRules.IsStorable(description))
            return Problems.Invalid($"A description can be at most {TextLimits.Description} characters.");

        // Null means the sender left it out, which must not wipe what is there.
        if (request.Checklist is not { Length: <= TextLimits.ChecklistItems } items
            || items.Any(i => i is null || TextRules.Required(i.Text, TextLimits.ChecklistItem) is null))
        {
            return Problems.Invalid(
                $"A checklist has at most {TextLimits.ChecklistItems} items of 1 to {TextLimits.ChecklistItem} characters.");
        }

        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        var card = await db.Cards.WithDetails().SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId, ct);
        if (card is null)
            return TypedResults.NotFound();
        if (card.ArchivedAt is not null)
            return Problems.Conflict(CardMessages.Archived);
        if (card.Version != request.Version)
            return Problems.Conflict(CardMessages.ChangedByOther);
        var target = await db.Lists.AsNoTracking()
            .SingleOrDefaultAsync(l => l.Id == request.ListId && l.BoardId == boardId, ct);
        if (target is null)
            return TypedResults.NotFound();
        if (target.RemovedAt is not null)
            return Problems.Conflict(CardMessages.ListRemoved);

        if (request.LabelIds?.Distinct().ToArray() is not { } labelIds
            || labelIds.Length != await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id), ct))
        {
            return Problems.Invalid("A card can only carry labels of its own board.");
        }

        if (request.AssigneeIds?.Distinct().ToArray() is not { } assigneeIds
            || assigneeIds.Length != await db.BoardMembers.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId), ct))
        {
            return Problems.Invalid("Only members of the board can be assigned.");
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        SetLabels(card, labelIds);
        SetAssignees(card, assigneeIds);
        SetChecklist(card, items);
        if (request.ListId != card.ListId)
            await db.PlaceAsync(card, request.ListId, int.MaxValue, ct);

        // Saving a card as it was changes nothing, so it must not make other people's copies stale.
        if (db.ChangeTracker.HasChanges())
        {
            card.Version++;
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Problems.Conflict(CardMessages.ChangedByOther);
            }

            await transaction.CommitAsync(ct);
        }

        return TypedResults.Ok(card.ToDto());
    }

    // Positions may have gaps, so an unchanged order is left alone rather than renumbered into a "change".
    private static void SetLabels(Card card, Guid[] labelIds)
    {
        if (card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId).SequenceEqual(labelIds))
            return;

        card.Labels.RemoveAll(l => !labelIds.Contains(l.LabelId));
        for (var position = 0; position < labelIds.Length; position++)
        {
            var link = card.Labels.SingleOrDefault(l => l.LabelId == labelIds[position]);
            if (link is null)
                card.Labels.Add(link = new CardLabel { LabelId = labelIds[position] });

            link.Position = position;
        }
    }

    private static void SetAssignees(Card card, Guid[] userIds)
    {
        if (card.Assignees.OrderBy(a => a.Position).Select(a => a.UserId).SequenceEqual(userIds))
            return;

        card.Assignees.RemoveAll(a => !userIds.Contains(a.UserId));
        for (var position = 0; position < userIds.Length; position++)
        {
            var assignee = card.Assignees.SingleOrDefault(a => a.UserId == userIds[position]);
            if (assignee is null)
                card.Assignees.Add(assignee = new CardAssignee { UserId = userIds[position] });

            assignee.Position = position;
        }
    }

    /// <summary>Makes the checklist what was sent, touching only the items that differ.</summary>
    private static void SetChecklist(Card card, ChecklistItemInput[] items)
    {
        var existing = card.Checklist.ToDictionary(i => i.Id);
        card.Checklist.RemoveAll(i => items.All(sent => sent.Id != i.Id));

        for (var position = 0; position < items.Length; position++)
        {
            var sent = items[position];
            if (sent.Id is not { } id || !existing.Remove(id, out var item))
                card.Checklist.Add(item = new ChecklistItem { Text = "" }); // the database assigns the id

            item.Text = sent.Text.Trim();
            item.IsDone = sent.IsDone;
            item.Position = position;
        }
    }
}

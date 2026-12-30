using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Cards;

internal static class SaveCard
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem, ProblemHttpResult>> HandleAsync(
        Guid cardId, SaveCardRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        var userId = user.UserId();
        var cards = db.Cards.VisibleTo(userId).Where(c => c.Id == cardId);
        if (await cards.Select(c => (Guid?)c.BoardId).SingleOrDefaultAsync(ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        await using var change = await db.LockBoardAsync(boardId, ct);
        if (await db.RoleOnAsync(boardId, userId, ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanEdit(role))
        {
            return TypedResults.Forbid(); // before the card, its version and the input are looked at
        }

        if (TextRules.Required(request.Title, Limits.CardTitle) is not { } title)
        {
            return Requests.Invalid(nameof(request.Title), $"Enter a card title of 1 to {Limits.CardTitle} characters.");
        }

        if (TextRules.Optional(request.Description, Limits.Description) is not { } description)
        {
            return Requests.Invalid(nameof(request.Description), $"A description has at most {Limits.Description} characters.");
        }

        if (ChecklistRules.Clean(request.Checklist) is not { } checklist)
        {
            return Requests.Invalid(
                nameof(request.Checklist),
                $"A checklist has at most {Limits.ChecklistItems} items of 1 to {Limits.ChecklistItem} characters.");
        }

        if (request.LabelIds is not { } labelIds || labelIds.Distinct().Count() != labelIds.Length)
        {
            return Requests.Invalid(nameof(request.LabelIds), "Choose each label once.");
        }

        if (request.AssigneeIds is not { } assigneeIds || assigneeIds.Distinct().Count() != assigneeIds.Length)
        {
            return Requests.Invalid(nameof(request.AssigneeIds), "Assign each member once.");
        }

        var card = await cards.Include(c => c.Checklist).Include(c => c.Labels).Include(c => c.Assignees).AsSplitQuery().SingleOrDefaultAsync(ct);
        if (card is null)
        {
            return TypedResults.NotFound();
        }

        if (!CardVersions.Allows(card.Version, card.ArchivedAt is not null, request.Version))
        {
            return Requests.Conflict(CardVersions.Outdated);
        }

        if (request.ListId != card.ListId)
        {
            if (!await db.Lists.VisibleTo(userId).AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId, ct))
            {
                // The card is still here, so this is not "not found": the dialog keeps the user's edits.
                return Requests.Invalid(nameof(request.ListId), "That list is no longer available. Choose another one.");
            }

            var last = await db.Cards.Where(c => c.ListId == request.ListId && c.ArchivedAt == null).MaxAsync(c => (int?)c.Position, ct);
            (card.ListId, card.Position) = (request.ListId, (last ?? -1) + 1);
        }

        var existing = card.Checklist.ToDictionary(i => i.Id);
        if (checklist.Any(i => i.Id is { } id && !existing.ContainsKey(id)))
        {
            return Requests.Invalid(nameof(request.Checklist), "A checklist item does not belong to this card.");
        }

        card.Checklist.RemoveAll(item => checklist.All(i => i.Id != item.Id));
        foreach (var (wanted, position) in checklist.Select((item, index) => (item, index)))
        {
            if (wanted.Id is { } id)
            {
                (existing[id].Text, existing[id].Done, existing[id].Position) = (wanted.Text, wanted.Done, position);
            }
            else
            {
                card.Checklist.Add(new ChecklistItem { Text = wanted.Text, Done = wanted.Done, Position = position });
            }
        }

        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id), ct) != labelIds.Length)
        {
            return Requests.Invalid(nameof(request.LabelIds), "A label does not belong to this board.");
        }

        if (await db.BoardMembers.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId), ct) != assigneeIds.Length)
        {
            return Requests.Invalid(nameof(request.AssigneeIds), "Only members of the board can be assigned.");
        }

        card.Assignees.RemoveAll(assignee => !assigneeIds.Contains(assignee.UserId));
        foreach (var (memberId, position) in assigneeIds.Select((id, index) => (id, index)))
        {
            if (card.Assignees.Find(a => a.UserId == memberId) is { } kept)
            {
                kept.Position = position;
            }
            else
            {
                card.Assignees.Add(new CardAssignee { UserId = memberId, Position = position });
            }
        }

        card.Labels.RemoveAll(label => !labelIds.Contains(label.LabelId));
        foreach (var (labelId, position) in labelIds.Select((id, index) => (id, index)))
        {
            if (card.Labels.Find(l => l.LabelId == labelId) is { } kept)
            {
                kept.Position = position;
            }
            else
            {
                card.Labels.Add(new CardLabel { LabelId = labelId, Position = position });
            }
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        card.Version++;

        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}

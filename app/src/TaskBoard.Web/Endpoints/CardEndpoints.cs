using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class CardEndpoints
{
    public static void MapCards(this IEndpointRouteBuilder api)
    {
        api.MapPost("/lists/{listId:guid}/cards", CreateAsync);
        api.MapGet("/cards/{cardId:guid}", GetAsync);
        api.MapPut("/cards/{cardId:guid}", UpdateAsync);
        api.MapDelete("/cards/{cardId:guid}", DeleteAsync);
        api.MapPost("/cards/{cardId:guid}/move", MoveAsync);
    }

    private static async Task<IResult> CreateAsync(
        Guid listId, CreateCardRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation)
    {
        if (await db.FindBoardOfListAsync(listId, user, cancellation) is not { } boardId)
        {
            return Results.NotFound();
        }

        if (!Validation.TryClean(request.Title, Limits.CardTitle, out var title))
        {
            return InvalidTitle();
        }

        await using var transaction = await db.LockBoardAsync(boardId, cancellation);
        var card = new Card { ListId = listId, Title = title, Position = await NextPositionAsync(db, listId, cancellation) };
        db.Cards.Add(card);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);

        return Results.Created($"/api/cards/{card.Id}", new { card.Id });
    }

    private static async Task<IResult> GetAsync(Guid cardId, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation)
    {
        if (await db.FindBoardOfCardAsync(cardId, user, cancellation) is null)
        {
            return Results.NotFound();
        }

        var card = await WithDetails(db.Cards.AsNoTracking()).SingleOrDefaultAsync(c => c.Id == cardId, cancellation);
        return card is null
            ? Results.NotFound()
            : Results.Ok(new CardDto(
                card.Id,
                card.ListId,
                card.Title,
                card.Description,
                card.DueDate,
                card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId).ToList(),
                card.Assignees.Select(a => a.UserId).ToList(),
                card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.IsDone)).ToList(),
                card.Version));
    }

    private static async Task<IResult> UpdateAsync(
        Guid cardId, UpdateCardRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation)
    {
        if (await db.FindBoardOfCardAsync(cardId, user, cancellation) is not { } boardId)
        {
            return Results.NotFound();
        }

        if (!Validation.TryClean(request.Title, Limits.CardTitle, out var title))
        {
            return InvalidTitle();
        }

        var description = request.Description?.ReplaceLineEndings("\n") ?? "";
        if (description.Length > Limits.Description)
        {
            return Validation.Invalid("description", $"The description can be at most {Limits.Description} characters.");
        }

        var checklist = request.Checklist ?? [];
        if (checklist.Count > Limits.ChecklistItems
            || checklist.Any(i => !Validation.TryClean(i.Text, Limits.ChecklistText, out _)))
        {
            return Validation.Invalid("checklist",
                $"A checklist can have {Limits.ChecklistItems} items of at most {Limits.ChecklistText} characters each.");
        }

        await using var transaction = await db.LockBoardAsync(boardId, cancellation);

        var card = await WithDetails(db.Cards).SingleOrDefaultAsync(c => c.Id == cardId, cancellation);
        if (card is null)
        {
            return Results.NotFound();
        }

        if (card.Version != request.Version)
        {
            return Results.Problem("Someone else changed this card. Close it and open it again.", statusCode: StatusCodes.Status409Conflict);
        }

        var labelIds = (request.LabelIds ?? []).Distinct().ToList();
        var knownLabels = await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id), cancellation);
        if (knownLabels != labelIds.Count)
        {
            return Validation.Invalid("labelIds", "A label does not belong to this board.");
        }

        var assigneeIds = (request.AssigneeIds ?? []).Distinct().ToList();
        var knownMembers = await db.BoardMembers.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId), cancellation);
        if (knownMembers != assigneeIds.Count)
        {
            return Validation.Invalid("assigneeIds", "Only members of the board can be assigned.");
        }

        if (request.ListId is { } listId && listId != card.ListId)
        {
            if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId, cancellation))
            {
                return Validation.Invalid("listId", "The list does not belong to this board.");
            }

            card.Position = await NextPositionAsync(db, listId, cancellation);
            card.ListId = listId;
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        card.Version++;

        card.Labels.RemoveAll(l => !labelIds.Contains(l.LabelId));
        foreach (var (labelId, position) in labelIds.Select((id, index) => (id, index)))
        {
            var existing = card.Labels.Find(l => l.LabelId == labelId);
            if (existing is null)
            {
                card.Labels.Add(new CardLabel { CardId = card.Id, LabelId = labelId, Position = position });
            }
            else
            {
                existing.Position = position;
            }
        }

        card.Assignees.RemoveAll(a => !assigneeIds.Contains(a.UserId));
        card.Assignees.AddRange(assigneeIds
            .Except(card.Assignees.Select(a => a.UserId))
            .Select(id => new CardAssignee { CardId = card.Id, UserId = id })
            .ToList());

        SyncChecklist(card, checklist);

        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteAsync(Guid cardId, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation)
    {
        if (await db.FindBoardOfCardAsync(cardId, user, cancellation) is not { } boardId)
        {
            return Results.NotFound();
        }

        // A move or save running at the same time must not find the card gone halfway through.
        await using var transaction = await db.LockBoardAsync(boardId, cancellation);
        await db.Cards.Where(c => c.Id == cardId).ExecuteDeleteAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.NoContent();
    }

    private static async Task<IResult> MoveAsync(
        Guid cardId, MoveCardRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation)
    {
        if (await db.FindBoardOfCardAsync(cardId, user, cancellation) is not { } boardId)
        {
            return Results.NotFound();
        }

        await using var transaction = await db.LockBoardAsync(boardId, cancellation);

        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId, cancellation);
        if (card is null)
        {
            return Results.NotFound();
        }

        if (!await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId, cancellation))
        {
            return Validation.Invalid("listId", "The list does not belong to this board.");
        }

        var target = await db.Cards
            .Where(c => c.ListId == request.ListId && c.Id != cardId)
            .OrderBy(c => c.Position).ThenBy(c => c.Id)
            .ToListAsync(cancellation);
        // A card that has meanwhile left the list cannot serve as an anchor; append in that case.
        var index = target.FindIndex(c => c.Id == request.BeforeCardId);
        target.Insert(index < 0 ? target.Count : index, card);

        card.ListId = request.ListId;
        for (var i = 0; i < target.Count; i++)
        {
            target[i].Position = i;
        }

        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.NoContent();
    }

    private static void SyncChecklist(Card card, List<ChecklistItemDto> items)
    {
        var existing = card.Checklist.ToDictionary(i => i.Id);
        var kept = new HashSet<Guid>();

        for (var position = 0; position < items.Count; position++)
        {
            var dto = items[position];
            if (dto.Id is { } id && existing.TryGetValue(id, out var item) && kept.Add(id))
            {
                item.Text = dto.Text.Trim();
                item.IsDone = dto.IsDone;
                item.Position = position;
            }
            else
            {
                var added = new ChecklistItem { CardId = card.Id, Text = dto.Text.Trim(), IsDone = dto.IsDone, Position = position };
                kept.Add(added.Id);
                card.Checklist.Add(added);
            }
        }

        card.Checklist.RemoveAll(i => !kept.Contains(i.Id));
    }

    private static IQueryable<Card> WithDetails(IQueryable<Card> cards) =>
        cards.Include(c => c.Labels).Include(c => c.Assignees).Include(c => c.Checklist).AsSplitQuery();

    private static async Task<int> NextPositionAsync(AppDbContext db, Guid listId, CancellationToken cancellation) =>
        (await db.Cards.Where(c => c.ListId == listId).MaxAsync(c => (int?)c.Position, cancellation) ?? -1) + 1;

    private static IResult InvalidTitle() =>
        Validation.Invalid("title", $"Enter a title of at most {Limits.CardTitle} characters.");
}

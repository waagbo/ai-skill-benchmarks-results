using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Boards;

public static class CardEndpoints
{
    public static void MapCardEndpoints(this RouteGroupBuilder board)
    {
        board.MapPost("/lists/{listId:guid}/cards", AddAsync);
        board.MapGet("/cards/{cardId:guid}", GetAsync);
        board.MapPut("/cards/{cardId:guid}", UpdateAsync);
        board.MapPut("/cards/{cardId:guid}/position", MoveAsync);
        board.MapDelete("/cards/{cardId:guid}", RemoveAsync);
    }

    // Every query below goes through the board in the route, so an id from another board finds nothing.
    private static IQueryable<Card> CardsOf(this AppDbContext db, Guid boardId) =>
        db.Cards.Where(c => c.List.BoardId == boardId);

    private static Task<IResult> AddAsync(Guid boardId, Guid listId, CreateCardRequest request, AppDbContext db) =>
        db.ChangeBoardAsync(boardId, async () =>
        {
            if (Validation.CheckText(request.Title, Limits.CardTitle, "title", "a title for the card", out var title) is { } invalid)
            {
                return invalid;
            }

            if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
            {
                return Results.NotFound();
            }

            if (await db.CardsOf(boardId).CountAsync() >= Limits.CardsPerBoard)
            {
                return Validation.Invalid("title", $"A board holds at most {Limits.CardsPerBoard} cards.");
            }

            var card = new Card
            {
                Id = Guid.CreateVersion7(),
                ListId = listId,
                Title = title,
                Position = await NextPositionAsync(db, listId),
            };
            db.Cards.Add(card);
            await db.SaveChangesAsync();
            return Results.Ok(new CardDto(card.Id, card.Title, "", null, 0, 0, [], []));
        });

    private static async Task<IResult> GetAsync(Guid boardId, Guid cardId, AppDbContext db)
    {
        var card = await db.CardsOf(boardId)
            .AsNoTracking()
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .Include(c => c.Checklist)
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.Id == cardId);
        if (card is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(new CardDetailsDto(
            card.Id,
            card.ListId,
            card.Title,
            card.Description,
            card.DueDate,
            [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
            [.. card.Assignees.Select(a => a.UserId)],
            [.. card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Text, i.IsDone))],
            card.Version));
    }

    private static Task<IResult> UpdateAsync(Guid boardId, Guid cardId, UpdateCardRequest request, AppDbContext db) =>
        db.ChangeBoardAsync(boardId, async () =>
        {
            if (Validation.CheckText(request.Title, Limits.CardTitle, "title", "a title for the card", out var title) is { } invalid)
            {
                return invalid;
            }

            var description = request.Description ?? "";
            if (description.Length > Limits.Description || description.Contains('\0'))
            {
                return Validation.Invalid("description", $"Use at most {Limits.Description} characters for the description.");
            }

            if (request.LabelIds is null || request.AssigneeIds is null || request.Checklist is null)
            {
                return Validation.Invalid("card", "The labels, assignees and checklist must be given.");
            }

            if (request.Checklist.Count > Limits.ChecklistItems)
            {
                return Validation.Invalid("checklist", $"A checklist holds at most {Limits.ChecklistItems} items.");
            }

            var checklist = new List<ChecklistItem>();
            foreach (var item in request.Checklist)
            {
                if (Validation.CheckText(item?.Text, Limits.ChecklistText, "checklist", "a checklist item", out var text) is { } invalidItem)
                {
                    return invalidItem;
                }

                checklist.Add(new ChecklistItem
                {
                    Id = Guid.CreateVersion7(),
                    CardId = cardId,
                    Text = text,
                    IsDone = item!.IsDone,
                    Position = checklist.Count,
                });
            }

            var card = await db.CardsOf(boardId)
                .Include(c => c.Labels)
                .Include(c => c.Assignees)
                .Include(c => c.Checklist)
                .AsSplitQuery()
                .SingleOrDefaultAsync(c => c.Id == cardId);
            if (card is null)
            {
                return Results.NotFound();
            }

            if (card.Version != request.Version)
            {
                return Results.Problem(
                    "Someone else changed this card after you opened it. Copy anything you want to keep, then show their changes.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            var labelIds = request.LabelIds.Distinct().ToList();
            if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id)) != labelIds.Count)
            {
                return Validation.Invalid("labelIds", "A label does not belong to this board.");
            }

            var assigneeIds = request.AssigneeIds.Distinct().ToList();
            if (await db.BoardMembers.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId)) != assigneeIds.Count)
            {
                return Validation.Invalid("assigneeIds", "Only members of the board can be assigned.");
            }

            if (request.MoveToListId is { } listId && listId != card.ListId)
            {
                if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
                {
                    return Validation.Invalid("moveToListId", "That list does not belong to this board.");
                }

                var position = await NextPositionAsync(db, listId);
                await CloseGapAsync(db, card);
                card.ListId = listId;
                card.Position = position;
            }

            card.Title = title;
            card.Description = description;
            card.DueDate = request.DueDate;
            card.Version++;

            card.Labels.RemoveAll(l => !labelIds.Contains(l.LabelId));
            for (var i = 0; i < labelIds.Count; i++)
            {
                var label = card.Labels.Find(l => l.LabelId == labelIds[i]);
                if (label is null)
                {
                    card.Labels.Add(new CardLabel { CardId = card.Id, LabelId = labelIds[i], Position = i });
                }
                else
                {
                    label.Position = i;
                }
            }

            card.Assignees.RemoveAll(a => !assigneeIds.Contains(a.UserId));
            card.Assignees.AddRange(assigneeIds
                .Where(id => card.Assignees.All(a => a.UserId != id))
                .Select(id => new CardAssignee { CardId = card.Id, UserId = id })
                .ToList());

            db.ChecklistItems.RemoveRange(card.Checklist.ToList());
            db.ChecklistItems.AddRange(checklist);

            await db.SaveChangesAsync();
            return Results.NoContent();
        });

    private static Task<IResult> MoveAsync(Guid boardId, Guid cardId, MoveCardRequest request, AppDbContext db) =>
        db.ChangeBoardAsync(boardId, async () =>
        {
            var card = await db.CardsOf(boardId).SingleOrDefaultAsync(c => c.Id == cardId);
            if (card is null || !await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId))
            {
                return Results.NotFound();
            }

            if (request.BeforeCardId == cardId)
            {
                return Results.NoContent();
            }

            var target = await db.Cards
                .Where(c => c.ListId == request.ListId && c.Id != cardId)
                .OrderBy(c => c.Position)
                .ToListAsync();

            var index = request.BeforeCardId is null ? target.Count : target.FindIndex(c => c.Id == request.BeforeCardId);
            if (index < 0)
            {
                return Results.Problem("The board has changed. Try the move again.", statusCode: StatusCodes.Status409Conflict);
            }

            if (card.ListId != request.ListId)
            {
                await CloseGapAsync(db, card);
                card.ListId = request.ListId;
            }

            target.Insert(index, card);
            for (var i = 0; i < target.Count; i++)
            {
                target[i].Position = i;
            }

            await db.SaveChangesAsync();
            return Results.NoContent();
        });

    private static Task<IResult> RemoveAsync(Guid boardId, Guid cardId, AppDbContext db) =>
        db.ChangeBoardAsync(boardId, async () =>
        {
            var card = await db.CardsOf(boardId).SingleOrDefaultAsync(c => c.Id == cardId);
            if (card is null)
            {
                return Results.NotFound();
            }

            await CloseGapAsync(db, card);
            db.Cards.Remove(card);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

    private static async Task<int> NextPositionAsync(AppDbContext db, Guid listId) =>
        await db.Cards.Where(c => c.ListId == listId).MaxAsync(c => (int?)c.Position) + 1 ?? 0;

    /// <summary>Moves up the cards below one that is about to leave its list.</summary>
    private static Task CloseGapAsync(AppDbContext db, Card leaving) =>
        db.Cards
            .Where(c => c.ListId == leaving.ListId && c.Position > leaving.Position)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Position, c => c.Position - 1));
}

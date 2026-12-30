using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

public static class CardEndpoints
{
    private static IResult NotFound => Problems.NotFound("Card not found");

    private static IResult Removed => Problems.Conflict("This card was removed", ErrorCodes.Stale);

    private static IResult ListRemoved => Problems.Conflict("That list was removed by someone else.", ErrorCodes.Stale);

    private static IResult ForeignList => Problems.Invalid("That list is not on this board.");

    public static void MapCardEndpoints(this IEndpointRouteBuilder board)
    {
        board.MapGet("/cards/{cardId:guid}", (Guid boardId, Guid cardId, BoardAccess access, AppDbContext db) =>
            access.Read(boardId, async (_, _) =>
                await Find(db.Cards.AsNoTracking(), boardId, cardId) switch
                {
                    null => NotFound,
                    { ArchivedAt: not null } => Removed,
                    var card => Results.Ok(ToDto(card)),
                }));

        board.MapPut("/cards/{cardId:guid}", (Guid boardId, Guid cardId, SaveCardRequest request, BoardAccess access, AppDbContext db) =>
            access.Change(boardId, _ => Save(db, boardId, cardId, request)));

        board.MapDelete("/cards/{cardId:guid}", (Guid boardId, Guid cardId, BoardAccess access, AppDbContext db, TimeProvider clock) =>
            access.Change(boardId, async _ =>
            {
                if (await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId) is not { } card)
                {
                    return NotFound;
                }

                card.ArchivedAt ??= clock.GetUtcNow();
                return Results.NoContent();
            }));

        board.MapPost("/cards/{cardId:guid}/move", (Guid boardId, Guid cardId, MoveCardRequest request, BoardAccess access, AppDbContext db) =>
            access.Change(boardId, _ => Move(db, boardId, cardId, request)));

        board.MapGet("/archive", (Guid boardId, BoardAccess access, AppDbContext db) =>
            access.Read(boardId, async (_, _) => Results.Ok(await db.Cards
                .Where(c => c.BoardId == boardId && c.ArchivedAt != null)
                .OrderByDescending(c => c.ArchivedAt)
                .Join(db.Lists, c => c.ListId, l => l.Id, (c, l) => new ArchivedCardDto(c.Id, c.Title, l.Name, c.ArchivedAt!.Value))
                .ToListAsync())));

        board.MapPost("/cards/{cardId:guid}/restore", (Guid boardId, Guid cardId, BoardAccess access, AppDbContext db) =>
            access.Change(boardId, async _ =>
            {
                if (await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId) is not { } card)
                {
                    return NotFound;
                }

                if (card.ArchivedAt is null)
                {
                    return Results.NoContent();
                }

                var lists = await ListEndpoints.Open(db, boardId).OrderBy(l => l.Position).ToListAsync();
                if ((lists.Find(l => l.Id == card.ListId) ?? lists.FirstOrDefault()) is not { } list)
                {
                    return Problems.Conflict("Add a list first, then restore the card.");
                }

                card.Position = await Bottom(db, list.Id);
                card.ListId = list.Id;
                card.ArchivedAt = null;
                card.Version++;
                card.PlaceVersion++;
                return Results.NoContent();
            }));
    }

    /// <summary>The position below every card of a list.</summary>
    public static async Task<int> Bottom(AppDbContext db, Guid listId) =>
        (await db.Cards.Where(c => c.ListId == listId && c.ArchivedAt == null).MaxAsync(c => (int?)c.Position) ?? -1) + 1;

    private static async Task<IResult> Save(AppDbContext db, Guid boardId, Guid cardId, SaveCardRequest request)
    {
        if (await Find(db.Cards, boardId, cardId) is not { } card)
        {
            return NotFound;
        }

        if (card.ArchivedAt is not null)
        {
            return Removed;
        }

        if (card.Version != request.Version)
        {
            return Problems.Conflict("Someone else has changed this card. Reload to see the current card.", ErrorCodes.Stale);
        }

        if (request is not { LabelIds: { } labelIds, AssigneeIds: { } assigneeIds, Checklist: { } checklist }
            || checklist.Contains(null!))
        {
            return Problems.Invalid("The card is incomplete.");
        }

        if (Input.Required(request.Title, Limits.Title, "A card title", out var title) is { } badTitle)
        {
            return badTitle;
        }

        var description = (request.Description ?? "").ReplaceLineEndings("\n");
        if (Input.Length(description, Limits.Description, "A description") is { } badDescription)
        {
            return badDescription;
        }

        var texts = new List<string>();
        foreach (var item in checklist)
        {
            if (Input.Required(item.Text, Limits.Title, "A checklist item", out var text) is { } badItem)
            {
                return badItem;
            }

            texts.Add(text);
        }

        var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == request.ListId && l.BoardId == boardId);
        if (list is null)
        {
            return ForeignList;
        }

        if (list.RemovedAt is not null)
        {
            return ListRemoved;
        }

        labelIds = [.. labelIds.Distinct()];
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id)) != labelIds.Count)
        {
            return Problems.Invalid("A label is not on this board.");
        }

        assigneeIds = [.. assigneeIds.Distinct()];
        if (await db.Memberships.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId)) != assigneeIds.Count)
        {
            return Problems.Invalid("Only members of the board can be assigned.");
        }

        var keptIds = checklist.Where(i => i.Id is not null).Select(i => i.Id!.Value).ToList();
        if (keptIds.Distinct().Count() != keptIds.Count || keptIds.Except(card.Checklist.Select(i => i.Id)).Any())
        {
            return Problems.Invalid("A checklist item is not on this card.");
        }

        if (card.ListId != list.Id)
        {
            card.Position = await Bottom(db, list.Id);
            card.ListId = list.Id;
            card.PlaceVersion++;
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        card.Version++;

        // Items stay in the order added: kept ones keep their position, new ones go after them.
        card.Checklist.RemoveAll(i => !keptIds.Contains(i.Id));
        var next = card.Checklist.Count == 0 ? 0 : card.Checklist.Max(i => i.Position) + 1;
        foreach (var (item, text) in checklist.Zip(texts))
        {
            if (card.Checklist.Find(i => i.Id == item.Id) is { } kept)
            {
                (kept.Text, kept.Done) = (text, item.Done);
            }
            else
            {
                var added = new ChecklistItem { Id = Guid.CreateVersion7(), CardId = card.Id, Text = text, Done = item.Done, Position = next++ };
                card.Checklist.Add(added);
                db.Add(added);
            }
        }

        card.Labels.RemoveAll(x => !labelIds.Contains(x.LabelId));
        for (var i = 0; i < labelIds.Count; i++)
        {
            if (card.Labels.Find(x => x.LabelId == labelIds[i]) is { } kept)
            {
                kept.Position = i;
            }
            else
            {
                db.Add(new CardLabel { CardId = card.Id, LabelId = labelIds[i], Position = i });
            }
        }

        card.Assignees.RemoveAll(x => !assigneeIds.Contains(x.UserId));
        for (var i = 0; i < assigneeIds.Count; i++)
        {
            if (card.Assignees.Find(x => x.UserId == assigneeIds[i]) is { } kept)
            {
                kept.Position = i;
            }
            else
            {
                db.Add(new CardAssignee { CardId = card.Id, UserId = assigneeIds[i], Position = i });
            }
        }

        return Results.NoContent();
    }

    private static async Task<IResult> Move(AppDbContext db, Guid boardId, Guid cardId, MoveCardRequest request)
    {
        if (await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId) is not { } card)
        {
            return NotFound;
        }

        if (card.ArchivedAt is not null)
        {
            return Removed;
        }

        if (card.PlaceVersion != request.PlaceVersion)
        {
            return Problems.Conflict("Someone else has moved this card. Reload to see where it is.", ErrorCodes.Stale);
        }

        var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == request.ListId && l.BoardId == boardId);
        if (list is null)
        {
            return ForeignList;
        }

        if (list.RemovedAt is not null)
        {
            return ListRemoved;
        }

        // Cards are never erased, so one of this board that has left the list is still found. It then lands at the bottom.
        if (request.BeforeCardId is { } before && !await db.Cards.AnyAsync(c => c.Id == before && c.BoardId == boardId))
        {
            return Problems.Invalid("That card is not on this board.");
        }

        var cards = await db.Cards
            .Where(c => c.ListId == list.Id && c.ArchivedAt == null && c.Id != card.Id)
            .OrderBy(c => c.Position)
            .ToListAsync();
        var at = cards.FindIndex(c => c.Id == request.BeforeCardId);
        cards.Insert(at < 0 ? cards.Count : at, card);
        for (var i = 0; i < cards.Count; i++)
        {
            cards[i].Position = i;
        }

        if (card.ListId != list.Id)
        {
            card.ListId = list.Id;
            card.Version++;
        }

        card.PlaceVersion++;
        return Results.NoContent();
    }

    private static Task<Card?> Find(IQueryable<Card> cards, Guid boardId, Guid cardId) => cards
        .Include(c => c.Checklist)
        .Include(c => c.Labels)
        .Include(c => c.Assignees)
        .AsSplitQuery()
        .SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId);

    private static CardDto ToDto(Card card) => new(
        card.Id,
        card.ListId,
        card.Title,
        card.Description,
        card.DueDate,
        [.. card.Labels.OrderBy(x => x.Position).Select(x => x.LabelId)],
        [.. card.Assignees.OrderBy(x => x.Position).Select(x => x.UserId)],
        [.. card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))],
        card.Version);
}

using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features;

public static class CardEndpoints
{
    public static void MapCardEndpoints(this RouteGroupBuilder api)
    {
        var board = api.MapBoardGroup();
        board.MapPost("/lists/{listId:guid}/cards", Create);
        board.MapGet("/archived-cards", ListArchived);

        var card = board.MapGroup("/cards/{cardId:guid}");
        card.MapGet("", Get);
        card.MapPut("", Update);
        card.MapPost("/move", Move);
        card.MapPost("/archive", Archive);
        card.MapPost("/restore", Restore);
    }

    private static async Task<IResult> Create(Guid listId, CreateCardRequest request, HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;
        if (!ApiResults.TryClean(request.Title, Limits.CardTitle, out var title))
        {
            return ApiResults.Invalid($"Give the card a title of at most {Limits.CardTitle} characters.");
        }

        await using var transaction = await db.LockBoardAsync(boardId);
        if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
        {
            return ApiResults.NotFound("That list does not exist.");
        }

        var card = new Card { ListId = listId, Title = title, Position = await NextPositionAsync(db, listId) };
        db.Cards.Add(card);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Ok(new CardSummary(card.Id, card.Title, "", null, [], [], 0, 0));
    }

    private static async Task<IResult> Get(Guid cardId, HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;

        var card = await CardsOf(db, boardId).AsNoTracking()
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .Include(c => c.Checklist.Where(i => i.RemovedAt == null).OrderBy(i => i.Position))
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.Id == cardId && c.ArchivedAt == null);

        if (card is null)
        {
            return CardGone();
        }

        var memberIds = await MemberIdsAsync(db, boardId);

        return Results.Ok(new CardDetail(
            card.Id,
            card.ListId,
            card.Title,
            card.Description,
            card.DueDate,
            [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
            [.. card.Assignees.Select(a => a.UserId).Where(memberIds.Contains)],
            [.. card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))],
            card.Version));
    }

    private static async Task<IResult> Update(Guid cardId, UpdateCardRequest request, HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;

        if (!ApiResults.TryClean(request.Title, Limits.CardTitle, out var title))
        {
            return ApiResults.Invalid($"Give the card a title of at most {Limits.CardTitle} characters.");
        }

        var description = (request.Description ?? "").ReplaceLineEndings("\n");
        if (description.Length > Limits.Description)
        {
            return ApiResults.Invalid($"The description can be at most {Limits.Description} characters.");
        }

        if (request.LabelIds is null || request.AssigneeIds is null || request.Checklist is null)
        {
            return ApiResults.Invalid("The card is incomplete.");
        }

        if (request.Checklist.Count > Limits.ChecklistItems
            || request.Checklist.Any(i => !ApiResults.TryClean(i.Text, Limits.ChecklistText, out _)))
        {
            return ApiResults.Invalid(
                $"A checklist has at most {Limits.ChecklistItems} items of at most {Limits.ChecklistText} characters.");
        }

        await using var transaction = await db.LockBoardAsync(boardId);

        var card = await CardsOf(db, boardId)
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .Include(c => c.Checklist.Where(i => i.RemovedAt == null))
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.Id == cardId && c.ArchivedAt == null);

        if (card is null)
        {
            return CardGone();
        }

        if (card.Version != request.Version)
        {
            return ApiResults.Conflict("Somebody else changed this card while you had it open. Close it and open it again.");
        }

        var labelIds = request.LabelIds.ToHashSet();
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id)) != labelIds.Count)
        {
            return ApiResults.Invalid("A label does not belong to this board.");
        }

        var memberIds = await MemberIdsAsync(db, boardId);
        var assigneeIds = request.AssigneeIds.ToHashSet();
        if (!assigneeIds.IsSubsetOf(memberIds))
        {
            return ApiResults.Invalid("Only members of the board can be assigned.");
        }

        var existingItems = card.Checklist.ToDictionary(i => i.Id);
        var sentItemIds = request.Checklist.Where(i => i.Id is not null).Select(i => i.Id!.Value).ToList();
        if (sentItemIds.Distinct().Count() != sentItemIds.Count || !sentItemIds.All(existingItems.ContainsKey))
        {
            return ApiResults.Invalid("The checklist does not match the card.");
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        card.Version++;

        card.Labels.RemoveAll(l => !labelIds.Contains(l.LabelId));
        var nextLabel = card.Labels.Count == 0 ? 0 : card.Labels.Max(l => l.Position) + 1;
        card.Labels.AddRange(request.LabelIds
            .Distinct()
            .Except(card.Labels.Select(l => l.LabelId))
            .ToList()
            .Select((id, i) => new CardLabel { CardId = card.Id, LabelId = id, Position = nextLabel + i }));

        // Assignments of former members are not shown to the client, so they are left alone.
        card.Assignees.RemoveAll(a => memberIds.Contains(a.UserId) && !assigneeIds.Contains(a.UserId));
        card.Assignees.AddRange(assigneeIds
            .Except(card.Assignees.Select(a => a.UserId))
            .Select(id => new CardAssignee { CardId = card.Id, UserId = id }));

        foreach (var removed in existingItems.Values.Where(i => !sentItemIds.Contains(i.Id)))
        {
            removed.RemovedAt = DateTimeOffset.UtcNow;
        }

        for (var position = 0; position < request.Checklist.Count; position++)
        {
            var sent = request.Checklist[position];
            ChecklistItem item;
            if (sent.Id is { } id)
            {
                item = existingItems[id];
            }
            else
            {
                item = new ChecklistItem { CardId = card.Id };
                db.Add(item);
            }

            item.Text = sent.Text.Trim();
            item.Done = sent.Done;
            item.Position = position;
        }

        if (request.Move is { } move && !await TryMoveAsync(db, boardId, card, move))
        {
            return ApiResults.Invalid("That list does not exist.");
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.NoContent();
    }

    private static async Task<IResult> Move(Guid cardId, MoveCardRequest request, HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;

        await using var transaction = await db.LockBoardAsync(boardId);
        var card = await CardsOf(db, boardId).SingleOrDefaultAsync(c => c.Id == cardId && c.ArchivedAt == null);
        if (card is null)
        {
            return CardGone();
        }

        if (!await TryMoveAsync(db, boardId, card, request))
        {
            return ApiResults.Invalid("That list does not exist.");
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.NoContent();
    }

    private static async Task<IResult> Archive(Guid cardId, HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;

        await using var transaction = await db.LockBoardAsync(boardId);
        var card = await CardsOf(db, boardId).SingleOrDefaultAsync(c => c.Id == cardId);
        if (card is null)
        {
            return CardGone();
        }

        card.ArchivedAt ??= DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.NoContent();
    }

    /// <summary>Puts an archived card back at the end of the list it was in.</summary>
    private static async Task<IResult> Restore(Guid cardId, HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;

        await using var transaction = await db.LockBoardAsync(boardId);
        var card = await CardsOf(db, boardId).SingleOrDefaultAsync(c => c.Id == cardId);
        if (card is null)
        {
            return CardGone();
        }

        if (card.ArchivedAt is not null)
        {
            card.Position = await NextPositionAsync(db, card.ListId);
            card.ArchivedAt = null;
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        return Results.NoContent();
    }

    private static async Task<IResult> ListArchived(HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;

        var cards = await CardsOf(db, boardId)
            .Where(c => c.ArchivedAt != null)
            .OrderByDescending(c => c.ArchivedAt)
            .Select(c => new ArchivedCardDto(c.Id, c.Title, c.List.Name, c.ArchivedAt!.Value))
            .ToListAsync();

        return Results.Ok(cards);
    }

    private static IQueryable<Card> CardsOf(AppDbContext db, Guid boardId) =>
        db.Cards.Where(c => c.List.BoardId == boardId);

    private static IResult CardGone() => ApiResults.NotFound("This card is no longer on the board.");

    private static async Task<HashSet<Guid>> MemberIdsAsync(AppDbContext db, Guid boardId) =>
        [.. await db.BoardMembers.Where(m => m.BoardId == boardId).Select(m => m.UserId).ToListAsync()];

    private static async Task<int> NextPositionAsync(AppDbContext db, Guid listId) =>
        (await db.Cards.Where(c => c.ListId == listId && c.ArchivedAt == null).MaxAsync(c => (int?)c.Position) ?? -1) + 1;

    /// <summary>Call with the board locked. The caller saves.</summary>
    private static async Task<bool> TryMoveAsync(AppDbContext db, Guid boardId, Card card, MoveCardRequest move)
    {
        if (!await db.Lists.AnyAsync(l => l.Id == move.ListId && l.BoardId == boardId))
        {
            return false;
        }

        // Dropping a card in front of itself leaves it where it is.
        if (move.BeforeCardId == card.Id && move.ListId == card.ListId)
        {
            return true;
        }

        var others = await db.Cards
            .Where(c => c.ListId == move.ListId && c.Id != card.Id && c.ArchivedAt == null)
            .OrderBy(c => c.Position).ThenBy(c => c.Id)
            .ToListAsync();

        // If the neighbour has gone in the meantime, the card goes last.
        var index = others.FindIndex(c => c.Id == move.BeforeCardId);
        others.Insert(index < 0 ? others.Count : index, card);

        card.ListId = move.ListId;
        for (var i = 0; i < others.Count; i++)
        {
            others[i].Position = i;
        }

        return true;
    }
}

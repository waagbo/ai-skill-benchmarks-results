using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class CardEndpoints
{
    public static void MapCards(this IEndpointRouteBuilder api)
    {
        var board = api.MapGroup("/boards/{boardId:guid}");

        board.MapPost("/lists/{listId:guid}/cards", (Guid boardId, Guid listId, CreateCardRequest request, ClaimsPrincipal user, BoardGate gate, AppDbContext db, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), async found =>
            {
                if (Text.Name(request.Title, Limits.CardTitle) is not { } title || request.Id == Guid.Empty)
                {
                    return Refusals.Invalid($"A card title has 1 to {Limits.CardTitle} characters.");
                }

                if (await db.Cards.FindAsync([request.Id], cancel) is { } existing)
                {
                    return existing.BoardId == found.Id ? null : Refusals.Invalid("That id is taken.");
                }

                var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == found.Id, cancel);
                if (list is null)
                {
                    return Refusals.NotOnBoard();
                }

                if (list.RemovedAt is not null)
                {
                    return Refusals.ListRemoved();
                }

                db.Cards.Add(new Card { Id = request.Id, BoardId = found.Id, ListId = list.Id, Title = title, Position = await BottomAsync(db, list.Id, cancel) });
                return null;
            }, cancel));

        board.MapPut("/cards/{cardId:guid}", (Guid boardId, Guid cardId, UpdateCardRequest request, ClaimsPrincipal user, BoardGate gate, AppDbContext db, TimeProvider clock, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), found => SaveAsync(db, found, cardId, request, clock.GetUtcNow(), cancel), cancel));

        board.MapPost("/cards/{cardId:guid}/move", (Guid boardId, Guid cardId, MoveCardRequest request, ClaimsPrincipal user, BoardGate gate, AppDbContext db, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), found => MoveAsync(db, found, cardId, request, cancel), cancel));

        // Removing a card works even when someone else has changed it: it can be restored.
        board.MapDelete("/cards/{cardId:guid}", (Guid boardId, Guid cardId, ClaimsPrincipal user, BoardGate gate, AppDbContext db, TimeProvider clock, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), async found =>
            {
                var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == found.Id, cancel);
                if (card is null)
                {
                    return Refusals.NotOnBoard();
                }

                if (card.RemovedAt is null)
                {
                    card.RemovedAt = clock.GetUtcNow();
                    card.Version++;
                }

                return null;
            }, cancel));

        board.MapGet("/archive", (Guid boardId, ClaimsPrincipal user, BoardGate gate, AppDbContext db, CancellationToken cancel) =>
            gate.ReadAsync(boardId, user.UserId(), found => db.Cards
                .Where(c => c.BoardId == found.Id && c.RemovedAt != null)
                .Join(db.Lists, c => c.ListId, l => l.Id, (c, l) => new { c.Id, c.Title, ListName = l.Name, c.RemovedAt })
                .OrderByDescending(c => c.RemovedAt).ThenBy(c => c.Id)
                .Select(c => new ArchivedCardDto(c.Id, c.Title, c.ListName))
                .ToListAsync(cancel), cancel));

        board.MapPost("/cards/{cardId:guid}/restore", (Guid boardId, Guid cardId, ClaimsPrincipal user, BoardGate gate, AppDbContext db, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), found => RestoreAsync(db, found, cardId, cancel), cancel));
    }

    private static async Task<IResult?> SaveAsync(AppDbContext db, Board board, Guid cardId, UpdateCardRequest request, DateTimeOffset now, CancellationToken cancel)
    {
        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == board.Id, cancel);
        if (card is null)
        {
            return Refusals.NotOnBoard();
        }

        if (card.LastChangeId == request.ChangeId)
        {
            return null;
        }

        if (card.Version != request.Version || card.RemovedAt is not null)
        {
            return Refusals.CardChanged();
        }

        if (Text.Name(request.Title, Limits.CardTitle) is not { } title)
        {
            return Refusals.Invalid($"A card title has 1 to {Limits.CardTitle} characters.");
        }

        if (request.Description.Length > Limits.Description || request.Description.Contains('\0'))
        {
            return Refusals.Invalid($"A description has up to {Limits.Description} characters.");
        }

        // The JSON options refuse a null field, but not a null inside a list.
        if (request.Checklist.Contains(null!))
        {
            return Refusals.Invalid($"A checklist item has 1 to {Limits.ItemText} characters.");
        }

        var texts = request.Checklist.Select(i => Text.Name(i.Text, Limits.ItemText)).ToList();
        var itemIds = request.Checklist.Select(i => i.Id).ToList();
        if (texts.Contains(null) || itemIds.Distinct().Count() != itemIds.Count || itemIds.Contains(Guid.Empty) || request.ChangeId == Guid.Empty)
        {
            return Refusals.Invalid($"A checklist item has 1 to {Limits.ItemText} characters.");
        }

        var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == request.ListId && l.BoardId == board.Id, cancel);
        if (list is null)
        {
            return Refusals.NotOnBoard();
        }

        if (list.RemovedAt is not null)
        {
            return Refusals.ListRemoved();
        }

        var labelIds = request.LabelIds.Distinct().ToList();
        var assigneeIds = request.AssigneeIds.Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == board.Id && labelIds.Contains(l.Id), cancel) != labelIds.Count
            || await db.Members.CountAsync(m => m.BoardId == board.Id && assigneeIds.Contains(m.UserId), cancel) != assigneeIds.Count
            || await db.ChecklistItems.AnyAsync(i => itemIds.Contains(i.Id) && i.CardId != card.Id, cancel))
        {
            return Refusals.NotOnBoard();
        }

        if (card.ListId != list.Id)
        {
            card.Position = await BottomAsync(db, list.Id, cancel);
            card.ListId = list.Id;
        }

        card.Title = title;
        card.Description = request.Description;
        card.DueDate = request.DueDate;
        card.Version++;
        card.LastChangeId = request.ChangeId;

        db.CardLabels.RemoveRange(await db.CardLabels.Where(l => l.CardId == card.Id && !labelIds.Contains(l.LabelId)).ToListAsync(cancel));
        var labelled = await db.CardLabels.Where(l => l.CardId == card.Id).Select(l => l.LabelId).ToListAsync(cancel);
        db.CardLabels.AddRange(labelIds.Except(labelled).Select(id => new CardLabel { CardId = card.Id, LabelId = id }));

        db.Assignees.RemoveRange(await db.Assignees.Where(a => a.CardId == card.Id && !assigneeIds.Contains(a.UserId)).ToListAsync(cancel));
        var assigned = await db.Assignees.Where(a => a.CardId == card.Id).Select(a => a.UserId).ToListAsync(cancel);
        db.Assignees.AddRange(assigneeIds.Except(assigned).Select(id => new CardAssignee { CardId = card.Id, UserId = id }));

        var items = await db.ChecklistItems.Where(i => i.CardId == card.Id).ToDictionaryAsync(i => i.Id, cancel);
        for (var position = 0; position < request.Checklist.Count; position++)
        {
            var wanted = request.Checklist[position];
            if (!items.Remove(wanted.Id, out var item))
            {
                item = new ChecklistItem { Id = wanted.Id, CardId = card.Id, Text = "" };
                db.ChecklistItems.Add(item);
            }

            (item.Text, item.Done, item.Position, item.RemovedAt) = (texts[position]!, wanted.Done, position, null);
        }

        // Items are never deleted, only marked as removed.
        foreach (var gone in items.Values)
        {
            gone.RemovedAt ??= now;
        }

        return null;
    }

    private static async Task<IResult?> MoveAsync(AppDbContext db, Board board, Guid cardId, MoveCardRequest request, CancellationToken cancel)
    {
        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == board.Id, cancel);
        if (card is null)
        {
            return Refusals.NotOnBoard();
        }

        if (request.ChangeId != Guid.Empty && card.LastChangeId == request.ChangeId)
        {
            return null;
        }

        if (card.Version != request.Version || card.RemovedAt is not null)
        {
            return Refusals.CardChanged();
        }

        var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == request.ListId && l.BoardId == board.Id, cancel);
        if (list is null)
        {
            return Refusals.NotOnBoard();
        }

        if (list.RemovedAt is not null)
        {
            return Refusals.ListRemoved();
        }

        // Renumbering the other cards is not a change to them: their versions stay.
        var cards = await db.Cards.Where(c => c.ListId == list.Id && c.RemovedAt == null && c.Id != card.Id).OrderBy(c => c.Position).ToListAsync(cancel);
        var index = cards.FindIndex(c => c.Id == request.BeforeCardId);
        cards.Insert(index < 0 ? cards.Count : index, card);
        for (var position = 0; position < cards.Count; position++)
        {
            cards[position].Position = position;
        }

        card.ListId = list.Id;
        card.Version++;
        card.LastChangeId = request.ChangeId;
        return null;
    }

    private static async Task<IResult?> RestoreAsync(AppDbContext db, Board board, Guid cardId, CancellationToken cancel)
    {
        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == board.Id, cancel);
        if (card is null)
        {
            return Refusals.NotOnBoard();
        }

        if (card.RemovedAt is null)
        {
            return null;
        }

        var lists = await db.Lists.Where(l => l.BoardId == board.Id && l.RemovedAt == null).OrderBy(l => l.Position).ToListAsync(cancel);
        var list = lists.Find(l => l.Id == card.ListId) ?? lists.FirstOrDefault();
        if (list is null)
        {
            return Refusals.Conflict("no_lists", "Add a list first, then restore the card.");
        }

        card.Position = await BottomAsync(db, list.Id, cancel);
        card.ListId = list.Id;
        card.RemovedAt = null;
        card.Version++;
        return null;
    }

    private static async Task<int> BottomAsync(AppDbContext db, Guid listId, CancellationToken cancel) =>
        (await db.Cards.Where(c => c.ListId == listId && c.RemovedAt == null).MaxAsync(c => (int?)c.Position, cancel) ?? -1) + 1;
}

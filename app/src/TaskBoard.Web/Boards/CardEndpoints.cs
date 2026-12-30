using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

public static class CardEndpoints
{
    public static void MapCardEndpoints(this RouteGroupBuilder api)
    {
        var board = api.MapGroup("/boards/{boardId:guid}");
        board.MapPost("/lists/{listId:guid}/cards", AddAsync);
        board.MapGet("/archive", ArchiveListAsync);

        var card = board.MapGroup("/cards/{cardId:guid}");
        card.MapGet("/", OpenAsync);
        card.MapPut("/", SaveAsync);
        card.MapPost("/move", DragAsync);
        card.MapPost("/archive", ArchiveAsync);
        card.MapPost("/restore", RestoreAsync);
    }

    private static Task<IResult> AddAsync(
        Guid boardId,
        Guid listId,
        CreateCardRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async _ =>
        {
            if (TextRules.CheckCardTitle(request.Title) is { } problem)
            {
                return Problems.Invalid(problem);
            }

            if ((await ListEndpoints.FindListAsync(db, boardId, listId, cancellation)).Refusal is { } noList)
            {
                return noList;
            }

            var card = new Card
            {
                Id = Guid.CreateVersion7(),
                BoardId = boardId,
                ListId = listId,
                Title = request.Title.Trim(),
                Position = await NextPositionAsync(db, listId, cancellation),
            };
            db.Cards.Add(card);
            return Results.Created((string?)null, new CreatedDto(card.Id));
        }, cancellation);

    private static async Task<IResult> OpenAsync(
        Guid boardId, Guid cardId, ClaimsPrincipal user, AppDbContext db, CancellationToken cancellation)
    {
        var userId = user.UserId();
        if (!await db.Boards.ReachableBy(userId).AnyAsync(b => b.Id == boardId, cancellation))
        {
            return BoardAccess.BoardNotFound();
        }

        var card = await db.Cards.AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.Checklist.Where(i => i.RemovedAt == null))
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId, cancellation);
        if (card is null)
        {
            return CardNotFound();
        }

        var members = await db.BoardMembers.Where(m => m.BoardId == boardId)
            .Select(m => m.UserId)
            .ToListAsync(cancellation);
        return Results.Ok(new CardDetailDto(
            card.Id,
            card.Title,
            card.Description,
            card.Due,
            card.ListId,
            [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
            [.. card.Assignees.Select(a => a.UserId).Where(members.Contains)],
            [.. card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))],
            card.Version,
            card.ArchivedAt is not null)
        {
            Comments = await CommentEndpoints.OfAsync(db, cardId, userId, cancellation),
        });
    }

    private static Task<IResult> SaveAsync(
        Guid boardId,
        Guid cardId,
        SaveCardRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        TimeProvider time,
        CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async _ =>
        {
            if (Check(request) is { } problem)
            {
                return Problems.Invalid(problem);
            }

            var card = await db.Cards
                .AsSplitQuery()
                .Include(c => c.Checklist.Where(i => i.RemovedAt == null))
                .Include(c => c.Labels)
                .Include(c => c.Assignees)
                .SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId, cancellation);
            if (card is null)
            {
                return CardNotFound();
            }

            if (card.ArchivedAt is not null)
            {
                return Refusals.Conflict(ErrorCodes.CardArchived, "Someone removed this card while it was open.");
            }

            if (card.Version != request.Version)
            {
                return Refusals.Conflict(ErrorCodes.CardChanged, "This card was changed after you opened it.");
            }

            if (card.ListId != request.ListId)
            {
                if ((await ListEndpoints.FindListAsync(db, boardId, request.ListId, cancellation)).Refusal is { } noList)
                {
                    return noList;
                }

                card.Position = await NextPositionAsync(db, request.ListId, cancellation);
                card.ListId = request.ListId;
                card.Placement++;
            }

            if (await SetLabelsAsync(db, card, request.LabelIds, cancellation) is { } wrongLabel)
            {
                return wrongLabel;
            }

            if (await SetAssigneesAsync(db, card, request.AssigneeIds, cancellation) is { } wrongAssignee)
            {
                return wrongAssignee;
            }

            if (SetChecklist(db, card, request.Checklist, time.GetUtcNow()) is { } wrongItem)
            {
                return wrongItem;
            }

            card.Title = request.Title.Trim();
            card.Description = request.Description ?? "";
            card.Due = request.Due;
            card.Version++;
            return Results.NoContent();
        }, cancellation);

    private static string? Check(SaveCardRequest request)
    {
        if (request.LabelIds is null || request.AssigneeIds is null || request.Checklist is null
            || request.Checklist.Any(item => item is null))
        {
            return "The card is incomplete.";
        }

        return TextRules.CheckCardTitle(request.Title)
            ?? TextRules.CheckDescription(request.Description)
            ?? request.Checklist
                .Select(item => TextRules.CheckChecklistItem(item.Text))
                .FirstOrDefault(problem => problem is not null);
    }

    private static async Task<IResult?> SetLabelsAsync(
        AppDbContext db, Card card, IReadOnlyList<Guid> wanted, CancellationToken cancellation)
    {
        var ids = wanted.Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == card.BoardId && ids.Contains(l.Id), cancellation) != ids.Count)
        {
            return Problems.Invalid("A label is not one of this board.");
        }

        card.Labels.RemoveAll(l => !ids.Contains(l.LabelId));
        foreach (var (id, position) in ids.Select((id, position) => (id, position)))
        {
            if (card.Labels.Find(l => l.LabelId == id) is { } label)
            {
                label.Position = position;
            }
            else
            {
                card.Labels.Add(new CardLabel { CardId = card.Id, LabelId = id, Position = position });
            }
        }

        return null;
    }

    private static async Task<IResult?> SetAssigneesAsync(
        AppDbContext db, Card card, IReadOnlyList<Guid> wanted, CancellationToken cancellation)
    {
        var members = await db.BoardMembers.Where(m => m.BoardId == card.BoardId)
            .Select(m => m.UserId)
            .ToListAsync(cancellation);
        var assigned = card.Assignees.Select(a => a.UserId).ToHashSet();
        if (wanted.Any(id => !members.Contains(id) && !assigned.Contains(id)))
        {
            return Refusals.Conflict(ErrorCodes.NotAMember, "Someone you assigned is no longer on this board.");
        }

        // Only members are taken off: a removed member's assignment comes back when they do.
        card.Assignees.RemoveAll(a => members.Contains(a.UserId) && !wanted.Contains(a.UserId));
        card.Assignees.AddRange(wanted.Distinct()
            .Where(id => !assigned.Contains(id))
            .Select(id => new CardAssignee { CardId = card.Id, UserId = id }));
        return null;
    }

    private static IResult? SetChecklist(
        AppDbContext db, Card card, IReadOnlyList<ChecklistItemDto> wanted, DateTimeOffset now)
    {
        var stored = card.Checklist.ToDictionary(i => i.Id);
        var kept = wanted.Where(i => i.Id is not null).Select(i => i.Id!.Value).ToList();
        if (kept.Distinct().Count() != kept.Count || kept.Any(id => !stored.ContainsKey(id)))
        {
            return Problems.Invalid("The checklist does not match the card.");
        }

        // Removed items stay in the database.
        foreach (var item in card.Checklist.Where(i => !kept.Contains(i.Id)))
        {
            item.RemovedAt = now;
        }

        foreach (var (item, position) in wanted.Select((item, position) => (item, position)))
        {
            if (item.Id is { } id)
            {
                (stored[id].Text, stored[id].Done, stored[id].Position) = (item.Text.Trim(), item.Done, position);
            }
            else
            {
                db.ChecklistItems.Add(new ChecklistItem
                {
                    Id = Guid.CreateVersion7(),
                    CardId = card.Id,
                    Text = item.Text.Trim(),
                    Done = item.Done,
                    Position = position,
                });
            }
        }

        return null;
    }

    private static Task<IResult> DragAsync(
        Guid boardId,
        Guid cardId,
        MoveCardRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async _ =>
        {
            var card = await db.Cards.SingleOrDefaultAsync(
                c => c.Id == cardId && c.BoardId == boardId, cancellation);
            if (card is null)
            {
                return CardNotFound();
            }

            if (card.ArchivedAt is not null || card.Placement != request.Placement)
            {
                return Refusals.Conflict(ErrorCodes.CardMoved, "Someone else moved or removed this card.");
            }

            var (list, noList) = await ListEndpoints.FindListAsync(db, boardId, request.ListId, cancellation);
            if (list is null)
            {
                return noList!;
            }

            var cards = await db.Cards
                .Where(c => c.ListId == list.Id && c.ArchivedAt == null)
                .OrderBy(c => c.Position)
                .ToListAsync(cancellation);
            if (request.OverCardId is { } over && cards.All(c => c.Id != over))
            {
                return Refusals.Conflict(ErrorCodes.CardMoved, "The card you dropped on has moved.");
            }

            List<Guid> before = [.. cards.Select(c => c.Id)];
            var order = CardOrder.Drop(before, card.Id, request.OverCardId);

            // A drop that changes nothing is not a move: an open dialog can still save the card.
            if (order.SequenceEqual(before))
            {
                return Results.NoContent();
            }

            var byId = cards.Append(card).DistinctBy(c => c.Id).ToDictionary(c => c.Id);
            for (var position = 0; position < order.Count; position++)
            {
                byId[order[position]].Position = position;
            }

            card.ListId = list.Id;
            card.Placement++;
            card.Version++;
            return Results.NoContent();
        }, cancellation);

    private static Task<IResult> ArchiveAsync(
        Guid boardId,
        Guid cardId,
        ClaimsPrincipal user,
        AppDbContext db,
        TimeProvider time,
        CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async _ =>
        {
            var card = await db.Cards.SingleOrDefaultAsync(
                c => c.Id == cardId && c.BoardId == boardId, cancellation);
            if (card is null)
            {
                return CardNotFound();
            }

            if (card.ArchivedAt is null)
            {
                card.ArchivedAt = time.GetUtcNow();
                card.Placement++;
                card.Version++;
            }

            return Results.NoContent();
        }, cancellation);

    private static Task<IResult> RestoreAsync(
        Guid boardId, Guid cardId, ClaimsPrincipal user, AppDbContext db, CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async _ =>
        {
            var card = await db.Cards.Include(c => c.List)
                .SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId, cancellation);
            if (card is null)
            {
                return CardNotFound();
            }

            if (card.ArchivedAt is null)
            {
                return Results.NoContent();
            }

            var list = card.List!;
            if (list.RemovedAt is not null)
            {
                list.RemovedAt = null;
                list.Position = await ListEndpoints.NextPositionAsync(db, boardId, cancellation);
            }

            card.Position = await NextPositionAsync(db, list.Id, cancellation);
            card.ArchivedAt = null;
            card.Placement++;
            card.Version++;
            return Results.NoContent();
        }, cancellation);

    private static async Task<IResult> ArchiveListAsync(
        Guid boardId, ClaimsPrincipal user, AppDbContext db, CancellationToken cancellation)
    {
        if (!await db.Boards.ReachableBy(user.UserId()).AnyAsync(b => b.Id == boardId, cancellation))
        {
            return BoardAccess.BoardNotFound();
        }

        return Results.Ok(await db.Cards
            .Where(c => c.BoardId == boardId && c.ArchivedAt != null)
            .OrderByDescending(c => c.ArchivedAt)
            .Select(c => new ArchivedCardDto(c.Id, c.Title, c.List!.Name))
            .ToListAsync(cancellation));
    }

    public static IResult CardNotFound() => Refusals.NotFound("This card does not exist.");

    /// <summary>The place after the last card of a list.</summary>
    private static async Task<int> NextPositionAsync(AppDbContext db, Guid listId, CancellationToken cancellation) =>
        (await db.Cards.Where(c => c.ListId == listId).MaxAsync(c => (int?)c.Position, cancellation) ?? -1) + 1;
}

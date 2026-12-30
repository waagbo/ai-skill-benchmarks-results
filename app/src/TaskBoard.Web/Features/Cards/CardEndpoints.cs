using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using TaskBoard.Shared;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Cards;

public static class CardEndpoints
{
    public static void MapCardEndpoints(this IEndpointRouteBuilder api)
    {
        var cards = api.MapGroup("/cards");
        cards.MapPost("/{cardId:guid}/move", MoveAsync);
        cards.MapGet("/{cardId:guid}", GetAsync);
        cards.MapPut("/{cardId:guid}", SaveAsync);
        cards.MapPost("/{cardId:guid}/archive", ArchiveAsync);
        cards.MapPost("/{cardId:guid}/restore", RestoreAsync);
        api.MapGet("/boards/{boardId:guid}/archived", ListArchivedAsync);
    }

    private static async Task<Results<Ok<CardDto>, NotFound, ProblemHttpResult>> GetAsync(
        Guid cardId, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.BoardOfCardAsync(cardId, ct) is null)
        {
            return TypedResults.NotFound();
        }

        var card = await db.Cards.AsSplitQuery()
            .Where(c => c.Id == cardId && c.ArchivedAt == null)
            .Select(BoardReader.ToCardDto)
            .SingleOrDefaultAsync(ct);
        return card is null ? Conflict(CardRules.Archived) : TypedResults.Ok(card);
    }

    private static async Task<Results<NoContent, NotFound, ValidationProblem, ProblemHttpResult>> SaveAsync(
        Guid cardId, SaveCardRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.BoardOfCardAsync(cardId, ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        if (TextRules.Required(request.Title, "Card title", TextRules.CardTitle) is { } titleError)
        {
            return Validation.Problem(titleError, "title");
        }

        var description = request.Description ?? "";
        if (!TextRules.IsStorable(description))
        {
            return Validation.Problem("Description contains a character that cannot be stored.", "description");
        }

        if (description.Length > TextRules.Description)
        {
            return Validation.Problem($"Description can be at most {TextRules.Description} characters.", "description");
        }

        var checklist = request.Checklist ?? [];
        if (checklist.Count > SaveCardRequest.MaximumChecklistItems)
        {
            return Validation.Problem($"A checklist can have at most {SaveCardRequest.MaximumChecklistItems} items.", "checklist");
        }

        if (checklist.Any(item => item is null || !TextRules.IsStorable(item.Text)))
        {
            return Validation.Problem("A checklist item is missing or contains a character that cannot be stored.", "checklist");
        }

        if (checklist.Any(item => item.Text is { } text && text.Trim().Length > TextRules.ChecklistItem))
        {
            return Validation.Problem($"A checklist item can be at most {TextRules.ChecklistItem} characters.", "checklist");
        }

        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        var card = await db.Cards
            .Include(c => c.Checklist).Include(c => c.Labels).Include(c => c.Assignees)
            .AsSplitQuery()
            .SingleAsync(c => c.Id == cardId, ct);
        if (CardRules.Refusal(card.ArchivedAt is not null, card.Version, request.Version) is { } refusal)
        {
            return Conflict(refusal);
        }

        // Read under the lock, so that nobody can leave the board between the check and the write.
        var labels = request.LabelIds ?? [];
        var assignees = request.AssigneeIds ?? [];
        var boardLabels = await db.Boards.Where(b => b.Id == boardId).SelectMany(b => b.Labels).Select(l => l.Id).ToListAsync(ct);
        var boardMembers = await db.Boards.Where(b => b.Id == boardId).SelectMany(b => b.Members).Select(m => m.UserId).ToListAsync(ct);
        if (!CardRules.AllFromBoard(labels, boardLabels))
        {
            return Validation.Problem("That label is not on this board.", "labelIds");
        }

        if (!CardRules.AllFromBoard(assignees, boardMembers))
        {
            return Validation.Problem("Only members of the board can be assigned.", "assigneeIds");
        }

        if (request.ListId != card.ListId)
        {
            var target = await db.Lists.SingleOrDefaultAsync(l => l.Id == request.ListId && l.BoardId == boardId, ct);
            if (target is null)
            {
                return TypedResults.NotFound();
            }

            if (target.RemovedAt is not null)
            {
                return Conflict(MoveRules.ListRemoved);
            }

            var last = await db.Cards.Where(c => c.ListId == target.Id && c.ArchivedAt == null).MaxAsync(c => (int?)c.Position, ct);
            card.ListId = target.Id;
            card.Position = (last ?? -1) + 1;
        }

        card.Title = request.Title.Trim();
        card.Description = description;
        card.DueDate = request.DueDate;
        CardEdits.ApplyChecklist(card, checklist);
        CardEdits.ApplyLabels(card, labels);
        CardEdits.ApplyAssignees(card, assignees);
        card.Version++;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> ArchiveAsync(
        Guid cardId, ArchiveCardRequest request, BoardAccess access, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        if (await access.BoardOfCardAsync(cardId, ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        var card = await db.Cards.SingleAsync(c => c.Id == cardId, ct);
        if (CardRules.Refusal(card.ArchivedAt is not null, card.Version, request.Version) is { } refusal)
        {
            return Conflict(refusal);
        }

        CardEdits.Archive(card, time.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound>> RestoreAsync(
        Guid cardId, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.BoardOfCardAsync(cardId, ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        var card = await db.Cards.Include(c => c.List).SingleAsync(c => c.Id == cardId, ct);

        // Already restored by someone else: the card is where the user wants it.
        if (card.ArchivedAt is not null)
        {
            var lastCard = await db.Cards.Where(c => c.ListId == card.ListId && c.ArchivedAt == null).MaxAsync(c => (int?)c.Position, ct);
            var lastList = await db.Lists.Where(l => l.BoardId == boardId).MaxAsync(l => l.Position, ct);
            CardEdits.Restore(card, card.List, lastCard, lastList);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<List<ArchivedCardDto>>, NotFound>> ListArchivedAsync(
        Guid boardId, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.RoleAsync(boardId, ct) is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(await db.Cards
            .Where(card => card.List.BoardId == boardId && card.ArchivedAt != null)
            .OrderByDescending(card => card.ArchivedAt)
            .Select(card => new ArchivedCardDto(
                card.Id, card.Title, card.List.Name,
                card.Labels.OrderBy(link => link.Position).Select(link => link.LabelId).ToList()))
            .ToListAsync(ct));
    }

    private static ProblemHttpResult Conflict(string message) =>
        TypedResults.Problem(message, statusCode: StatusCodes.Status409Conflict);

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> MoveAsync(
        Guid cardId, MoveCardRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.BoardOfCardAsync(cardId, ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        var card = await db.Cards.SingleAsync(c => c.Id == cardId, ct);
        var target = await db.Lists.SingleOrDefaultAsync(l => l.Id == request.TargetListId && l.BoardId == boardId, ct);
        if (target is null)
        {
            return TypedResults.NotFound();
        }

        if (MoveRules.Refusal(card.ArchivedAt is not null, card.ListId, request.ExpectedListId, target.RemovedAt is not null) is { } refusal)
        {
            return Conflict(refusal);
        }

        var cards = await db.Cards
            .Where(c => c.ListId == target.Id && c.ArchivedAt == null)
            .OrderBy(c => c.Position).ThenBy(c => c.Id)
            .ToListAsync(ct);
        if (card.ListId != target.Id)
        {
            card.ListId = target.Id;
            card.Version++;
            cards.Add(card);
        }

        BoardLock.Renumber(cards, CardOrder.Insert(cards.Select(c => c.Id), card.Id, request.BeforeCardId));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}

using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Rules;
using static TaskBoard.Web.Endpoints.BoardEndpoints;

namespace TaskBoard.Web.Endpoints;

public static class CardEndpoints
{
    private static readonly RuleError NoSuchCard = RuleError.NotFound("That card is not on this board.");

    public static void MapCardEndpoints(this IEndpointRouteBuilder board)
    {
        board.MapPost("/lists/{listId:guid}/cards", (Guid boardId, Guid listId, CreateCardRequest request, ClaimsPrincipal principal, AppDbContext db) =>
            ChangeBoardAsync(db, boardId, principal, async _ =>
            {
                if (TextRules.Require(request.Title, "A card title", Limits.CardTitle, out var title) is { } error)
                {
                    return error;
                }

                if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
                {
                    return RuleError.NotFound("That list is not on this board.");
                }

                db.Cards.Add(new Card { ListId = listId, Title = title, Position = await EndOfAsync(db, listId) });
                return null;
            }));

        var cards = board.MapGroup("/cards/{cardId:guid}");

        cards.MapPut("", (Guid boardId, Guid cardId, UpdateCardRequest request, ClaimsPrincipal principal, AppDbContext db) =>
            ChangeBoardAsync(db, boardId, principal, _ => UpdateAsync(db, boardId, cardId, request)));

        cards.MapPost("/move", (Guid boardId, Guid cardId, MoveCardRequest request, ClaimsPrincipal principal, AppDbContext db) =>
            ChangeBoardAsync(db, boardId, principal, async _ =>
            {
                var card = await FindAsync(db.Cards, boardId, cardId);
                if (card is null || !await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId))
                {
                    return NoSuchCard;
                }

                if (CardRules.NotMoved(card, request.MoveCount) is { } error)
                {
                    return error;
                }

                await PlaceAsync(db, card, request.ListId, request.BeforeCardId);
                return null;
            }));

        cards.MapPost("/archive", (Guid boardId, Guid cardId, ArchiveCardRequest request, ClaimsPrincipal principal, AppDbContext db) =>
            ChangeBoardAsync(db, boardId, principal, async _ =>
                await FindAsync(db.Cards, boardId, cardId) is { } card
                    ? CardRules.Archive(card, request.Version, request.MoveCount, DateTimeOffset.UtcNow)
                    : NoSuchCard));

        cards.MapPost("/restore", (Guid boardId, Guid cardId, ClaimsPrincipal principal, AppDbContext db) =>
            ChangeBoardAsync(db, boardId, principal, async _ =>
                await FindAsync(db.Cards, boardId, cardId) is { } card
                    ? CardRules.Restore(card, await EndOfAsync(db, card.ListId))
                    : NoSuchCard));

        board.MapGet("/archived-cards", async (Guid boardId, ClaimsPrincipal principal, AppDbContext db) =>
            await BoardQueries.ArchivedCardsAsync(db, boardId, principal.GetUserId()) is { } archived
                ? Results.Ok(archived)
                : Results.NotFound());
    }

    private static Task<Card?> FindAsync(IQueryable<Card> cards, Guid boardId, Guid cardId) =>
        cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List!.BoardId == boardId);

    private static async Task<RuleError?> UpdateAsync(AppDbContext db, Guid boardId, Guid cardId, UpdateCardRequest request)
    {
        var card = await FindAsync(
            db.Cards.Include(c => c.Checklist).Include(c => c.Labels).Include(c => c.Assignees),
            boardId,
            cardId);
        if (card is null)
        {
            return NoSuchCard;
        }

        var contents = new CardRules.BoardContents(
            (await db.Lists.Where(l => l.BoardId == boardId).Select(l => l.Id).ToListAsync()).ToHashSet(),
            (await db.Labels.Where(l => l.BoardId == boardId).Select(l => l.Id).ToListAsync()).ToHashSet(),
            (await db.BoardMembers.Where(m => m.BoardId == boardId).Select(m => m.UserId).ToListAsync()).ToHashSet());

        if (CardRules.Edit(card, request, contents) is { } error)
        {
            return error;
        }

        if (request.MoveToListId is { } listId && listId != card.ListId)
        {
            await PlaceAsync(db, card, listId, beforeCardId: null);
        }

        return null;
    }

    private static async Task<int> EndOfAsync(AppDbContext db, Guid listId) =>
        Ordering.After(await db.Cards.Where(c => c.ListId == listId && c.ArchivedAt == null).Select(c => c.Position).ToListAsync());

    private static async Task PlaceAsync(AppDbContext db, Card card, Guid listId, Guid? beforeCardId)
    {
        var others = await db.Cards
            .Where(c => c.ListId == listId && c.Id != card.Id && c.ArchivedAt == null)
            .OrderBy(c => c.Position).ThenBy(c => c.Id)
            .ToListAsync();

        Ordering.PlaceCard(card, others, listId, beforeCardId);
    }
}

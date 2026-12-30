using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Boards;

public static class CardEndpoints
{
    /// <param name="board">The group of <see cref="BoardAccess.MapBoard"/>.</param>
    public static void MapCardApi(this RouteGroupBuilder board)
    {
        board.MapPost("/lists/{listId:guid}/cards", async (
            Guid listId, HttpContext context, NewCardRequest request, IOptions<Limits> limits, AppDbContext db,
            CancellationToken cancel) =>
        {
            if (NewItem.RefuseWithoutId(request.Id) is { } noId)
            {
                return noId;
            }

            if (limits.Value.Accept(request.Title, "title", out var title) is { } refusal)
            {
                return refusal;
            }

            var boardId = context.Membership().BoardId;
            return await BoardChange.ChangeAsync(db, boardId, async () =>
            {
                var storedOn = await db.Cards
                    .Where(c => c.Id == request.Id)
                    .Join(db.Lists, c => c.ListId, l => l.Id, (c, l) => (Guid?)l.BoardId)
                    .SingleOrDefaultAsync(cancel);
                if (storedOn is not null)
                {
                    return NewItem.Again(request.Id, here: storedOn == boardId);
                }

                if (!await db.ListsOn(boardId).AnyAsync(l => l.Id == listId, cancel))
                {
                    return ListEndpoints.NoSuchList();
                }

                var position = await BoardChange.NextPositionAsync(db.CardsIn(listId), cancel);
                db.Cards.Add(new Card { Id = request.Id, ListId = listId, Title = title, Position = position });
                return NewItem.Made(request.Id);
            }, cancel);
        });

        var card = board.MapGroup("/cards/{cardId:guid}");

        card.MapGet("", async (Guid cardId, HttpContext context, AppDbContext db, CancellationToken cancel) =>
            await BoardReading.CardAsync(db, context.Membership().BoardId, cardId, cancel) is { } details
                ? Results.Ok(details)
                : NoSuchCard());

        // The whole card at once, stored whole or not at all.
        card.MapPut("", async (
            Guid cardId, HttpContext context, SaveCardRequest request, IOptions<Limits> limits, AppDbContext db,
            CancellationToken cancel) =>
        {
            if (request.Content is null)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest, detail: "The request has no card.");
            }

            var asked = request.Content.Stored();
            if ((limits.Value.Accept(asked.Title, "title", out _)
                    ?? limits.Value.AcceptDescription(asked.Description!)
                    ?? asked.Checklist!
                        .Select(item => limits.Value.Accept(item.Text, "checklist item", out _))
                        .FirstOrDefault(answer => answer is not null)) is { } refusal)
            {
                return refusal;
            }

            var boardId = context.Membership().BoardId;
            return await BoardChange.ChangeAsync(db, boardId, async () =>
            {
                var stored = await db.EverOn(boardId).WithParts().SingleOrDefaultAsync(c => c.Id == cardId, cancel);
                if (IsRefused(stored, request.Version, "you opened it", "nothing was saved", out var outdated))
                {
                    return outdated;
                }

                var members = await db.BoardMembers
                    .Where(m => m.BoardId == boardId)
                    .Select(m => m.UserId)
                    .ToHashSetAsync(cancel);
                if (await CardParts.RefuseAsync(db, boardId, stored, asked, members, cancel) is { } notThere)
                {
                    return notThere;
                }

                // From here on the save is about what the dialog could show.
                var seen = asked with
                {
                    AssigneeIds = Assignment.Saved(
                        stored.Assignees.Select(a => a.UserId), asked.AssigneeIds!, members, request.OfferedMemberIds),
                };

                // A save that changes nothing leaves the version, so that it is in nobody's way.
                if (seen == stored.Content(members))
                {
                    return Results.NoContent();
                }

                if (asked.ListId != stored.ListId)
                {
                    if (!await db.ListsOn(boardId).AnyAsync(l => l.Id == asked.ListId, cancel))
                    {
                        return ListNotThere();
                    }

                    await MoveToBottomAsync(db, stored, asked.ListId, cancel);
                }

                stored.Title = asked.Title!;
                stored.Description = asked.Description!;
                stored.DueDate = asked.DueDate;
                CardParts.Apply(db, stored, seen, members);
                stored.Version++;
                return Results.NoContent();
            }, cancel);
        });

        // A drag: the card goes to a place in a list, and the lists it leaves and enters are numbered again.
        card.MapPost("/move", (
            Guid cardId, HttpContext context, MoveCardRequest request, AppDbContext db, CancellationToken cancel) =>
        {
            var boardId = context.Membership().BoardId;
            return BoardChange.ChangeAsync(db, boardId, async () =>
            {
                var stored = await db.EverOn(boardId).SingleOrDefaultAsync(c => c.Id == cardId, cancel);
                if (IsRefused(stored, request.Version, "the board was loaded", "it was not moved", out var outdated))
                {
                    return outdated;
                }

                if (!await db.ListsOn(boardId).AnyAsync(l => l.Id == request.ListId, cancel))
                {
                    return ListNotThere();
                }

                var target = await db.CardsIn(request.ListId).InOrder().ToListAsync(cancel);
                var order = Ordering.PlaceAfter(target.Select(c => c.Id), cardId, request.AfterCardId);
                if (order is null)
                {
                    return Conflict("The card above that place is not in that list any more", "the card was not moved");
                }

                // Dropped where it is: nothing changes, and the version stays out of everyone's way.
                if (request.ListId == stored.ListId && order.SequenceEqual(target.Select(c => c.Id)))
                {
                    return Results.NoContent();
                }

                var byId = target.Where(c => c.Id != cardId).Append(stored).ToDictionary(c => c.Id);
                if (request.ListId != stored.ListId)
                {
                    await LeaveListAsync(db, stored, cancel);
                    stored.ListId = request.ListId;
                }

                BoardChange.Renumber(order.Select(id => byId[id]));
                stored.Version++;
                return Results.NoContent();
            }, cancel);
        });

        card.MapPost("/restore", (Guid cardId, HttpContext context, AppDbContext db, CancellationToken cancel) =>
        {
            var boardId = context.Membership().BoardId;
            return BoardChange.ChangeAsync(db, boardId, async () =>
            {
                var stored = await db.EverOn(boardId).SingleOrDefaultAsync(c => c.Id == cardId, cancel);
                if (stored is null)
                {
                    return NoSuchCard();
                }

                // Restored already, by this request sent again or by someone else: done.
                if (stored.ArchivedAt is null)
                {
                    return Results.NoContent();
                }

                var lists = await db.ListsOn(boardId).InOrder().Select(l => l.Id).ToListAsync(cancel);
                if (Restoring.ListFor(stored.ListId, lists) is not { } listId)
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        detail: "This board has no lists. Add a list first.");
                }

                stored.Position = await BoardChange.NextPositionAsync(db.CardsIn(listId), cancel);
                stored.ListId = listId;
                stored.ArchivedAt = null;
                stored.Version++;
                return Results.NoContent();
            }, cancel);
        });

        // Asks for no version: the card is archived with the newest content.
        card.MapDelete("", (Guid cardId, HttpContext context, AppDbContext db, CancellationToken cancel) =>
        {
            var boardId = context.Membership().BoardId;
            return BoardChange.ChangeAsync(db, boardId, async () =>
            {
                var stored = await db.EverOn(boardId).SingleOrDefaultAsync(c => c.Id == cardId, cancel);
                if (stored is null)
                {
                    return NoSuchCard();
                }

                // Removed already, by this request sent again or by someone else: done.
                if (stored.ArchivedAt is null)
                {
                    stored.ArchivedAt = DateTimeOffset.UtcNow;
                    stored.Version++;
                }

                return Results.NoContent();
            }, cancel);
        });
    }

    // Inside a change of the board's order.
    private static async Task MoveToBottomAsync(AppDbContext db, Card card, Guid listId, CancellationToken cancel)
    {
        await LeaveListAsync(db, card, cancel);
        card.Position = await BoardChange.NextPositionAsync(db.CardsIn(listId), cancel);
        card.ListId = listId;
    }

    // Renumbers the list that the card is about to leave. Inside a change of the board's order.
    private static async Task LeaveListAsync(AppDbContext db, Card card, CancellationToken cancel) =>
        BoardChange.Renumber(
            await db.CardsIn(card.ListId).Where(c => c.Id != card.Id).InOrder().ToListAsync(cancel));

    // Not the 404 of the lists' own routes: the card is there, and what asks for that list is at fault.
    private static IResult ListNotThere() => Results.Problem(
        statusCode: StatusCodes.Status400BadRequest, detail: "This list is not on the board any more.");

    // Why a change that was made on the card as read before cannot be stored: the card is gone, or is not as
    // it was read.
    private static bool IsRefused(
        [NotNullWhen(false)] Card? stored, int version, string readWhen, string so,
        [NotNullWhen(true)] out IResult? refusal)
    {
        refusal = stored is null ? NoSuchCard()
            : stored.ArchivedAt is not null ? Conflict("This card has been removed", so)
            : stored.Version != version ? Conflict($"This card has changed since {readWhen}", so)
            : null;
        return refusal is not null;
    }

    private static IResult Conflict(string why, string so) =>
        Results.Problem(statusCode: StatusCodes.Status409Conflict, detail: $"{why}, so {so}.");

    private static IResult NoSuchCard() => Results.Problem(
        statusCode: StatusCodes.Status404NotFound, detail: "This card is not on the board any more.");
}

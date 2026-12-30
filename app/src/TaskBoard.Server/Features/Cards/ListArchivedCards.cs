using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Cards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Cards;

internal static class ListArchivedCards
{
    public static async Task<IResult> HandleAsync(
        Guid boardId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel)
    {
        var board = db.Boards.VisibleTo(principal.GetUserId()).Where(board => board.Id == boardId);
        if (!await board.AnyAsync(cancel))
        {
            return Results.NotFound();
        }

        // Removed lists included: a card is listed with the list it came from, whatever became of that.
        return Results.Ok(await board
            .SelectMany(board => board.Lists)
            .SelectMany(list => list.Cards, (list, card) => new { List = list, Card = card })
            .Where(pair => pair.Card.IsArchived)
            .OrderBy(pair => pair.Card.Title).ThenBy(pair => pair.Card.Id)
            .Select(pair => new ArchivedCard(pair.Card.Id, pair.Card.Title, pair.List.Name))
            .ToListAsync(cancel));
    }
}

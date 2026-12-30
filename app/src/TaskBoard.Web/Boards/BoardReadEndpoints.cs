using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Cards;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

internal static class BoardReadEndpoints
{
    public static void MapBoardRead(this IEndpointRouteBuilder api)
    {
        api.MapGet("/boards/{boardId:guid}", GetAsync);
        api.MapDelete("/boards/{boardId:guid}", DeleteBoard.HandleAsync);
    }

    private static async Task<Results<Ok<BoardDto>, NotFound>> GetAsync(
        Guid boardId, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var board = await db.Boards.VisibleTo(userId)
            .AsNoTracking()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists)
            .AsSplitQuery()
            .SingleOrDefaultAsync(b => b.Id == boardId, ct);
        if (board is null)
            return TypedResults.NotFound();

        var cards = (await db.Cards.AsNoTracking()
                .Where(c => c.BoardId == boardId && c.ArchivedAt == null)
                .WithDetails()
                .ToListAsync(ct))
            .ToLookup(c => c.ListId);

        return TypedResults.Ok(new BoardDto(
            board.Id,
            board.Name,
            board.OwnerId == userId,
            board.Members.OrderByDescending(m => m.UserId == board.OwnerId).ThenBy(m => m.AddedAt).ThenBy(m => m.UserId)
                .Select(m => new MemberDto(m.UserId, m.User.DisplayName, m.User.Email!, m.UserId == board.OwnerId))
                .ToArray(),
            board.Labels.OrderBy(l => l.Position).ThenBy(l => l.Id).Select(l => new LabelDto(l.Id, l.Name, l.Color)).ToArray(),
            board.Lists.Where(l => l.RemovedAt is null).OrderBy(l => l.Position)
                .Select(l => new ListDto(l.Id, l.Name,
                    cards[l.Id].OrderBy(c => c.Position).Select(c => c.ToDto()).ToArray()))
                .ToArray()));
    }
}

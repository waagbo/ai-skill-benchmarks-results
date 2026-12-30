using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskBoard.Server.Auth;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Boards;

public static class BoardEndpoints
{
    public static void MapBoardApi(this RouteGroupBuilder api)
    {
        var boards = api.MapGroup(ApiRoutes.Boards);

        boards.MapGet("", async (ClaimsPrincipal user, AppDbContext db, CancellationToken cancel) =>
        {
            var userId = user.Id();
            return await db.MembershipsOf(userId)
                .OrderBy(m => m.Board.Name).ThenBy(m => m.BoardId)
                .Select(m => new BoardSummary(m.BoardId, m.Board.Name))
                .ToListAsync(cancel);
        });

        // The creator is the Owner. A new board has the five labels and no lists.
        boards.MapPost("", async (
            NewBoardRequest request, ClaimsPrincipal user, IOptions<Limits> limits, AppDbContext db,
            CancellationToken cancel) =>
        {
            if (NewItem.RefuseWithoutId(request.Id) is { } noId)
            {
                return noId;
            }

            if (limits.Value.Accept(request.Name, "name", out var name) is { } refusal)
            {
                return refusal;
            }

            var userId = user.Id();
            await using var transaction = await db.Database.BeginTransactionAsync(cancel);
            // The same request sent twice at once: the second waits here and then finds the first one's board.
            await db.Database.ExecuteSqlAsync(
                $"select pg_advisory_xact_lock(hashtextextended({request.Id.ToString()}, 0))", cancel);
            if (await db.Boards.AnyAsync(b => b.Id == request.Id, cancel))
            {
                var own = await db.BoardMembers.AnyAsync(
                    m => m.BoardId == request.Id && m.UserId == userId && m.Role == BoardRole.Owner, cancel);
                return NewItem.Again(request.Id, here: own);
            }

            var board = new Board { Id = request.Id, Name = name };
            board.Members.Add(new BoardMember { UserId = userId, Role = BoardRole.Owner });
            board.Labels.AddRange(Label.ForNewBoard());
            db.Boards.Add(board);
            await db.SaveChangesAsync(cancel);
            await transaction.CommitAsync(cancel);
            return NewItem.Made(board.Id);
        });

        var board = boards.MapBoard();
        board.MapListApi();
        board.MapCardApi();
        board.MapLabelApi();
        board.MapMemberApi();

        board.MapGet("/archived-cards", (HttpContext context, AppDbContext db, CancellationToken cancel) =>
            BoardReading.ArchivedCardsAsync(db, context.Membership().BoardId, cancel));

        board.MapGet("", (HttpContext context, AppDbContext db, CancellationToken cancel) =>
            BoardReading.ReadAsync(db, context.Membership(), cancel));

        // Nothing on the board is touched (ADR 0002): the board is archived, and nobody finds it any more.
        board.MapOwnerOnly(BoardRoles.MayDeleteBoard).MapDelete("", async (
            HttpContext context, AppDbContext db, CancellationToken cancel) =>
        {
            var boardId = context.Membership().BoardId;
            await db.Boards
                .Where(b => b.Id == boardId && b.ArchivedAt == null)
                .ExecuteUpdateAsync(
                    archived => archived.SetProperty(b => b.ArchivedAt, DateTimeOffset.UtcNow), cancel);
            return Results.NoContent();
        });
    }
}

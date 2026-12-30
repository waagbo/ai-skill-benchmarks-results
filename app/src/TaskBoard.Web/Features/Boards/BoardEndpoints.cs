using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Auth;

namespace TaskBoard.Web.Features.Boards;

internal static class BoardEndpoints
{
    public static void MapBoards(this IEndpointRouteBuilder api)
    {
        var boards = api.MapGroup("/boards");
        boards.MapGet("/", ListAsync);
        boards.MapPost("/", CreateAsync);
        boards.MapGet("/{boardId:guid}", GetAsync);
        boards.MapDelete("/{boardId:guid}", DeleteAsync);
    }

    private static async Task<Ok<List<BoardSummary>>> ListAsync(
        ClaimsPrincipal user, BoardDbContext db, CancellationToken cancellationToken) =>
        TypedResults.Ok(await db.Boards
            .VisibleTo(user.Id())
            .OrderBy(b => b.CreatedAt)
            .ThenBy(b => b.Id)
            .Select(b => new BoardSummary(b.Id, b.Name))
            .ToListAsync(cancellationToken));

    private static async Task<Results<Created<BoardSummary>, ProblemHttpResult>> CreateAsync(
        CreateBoardRequest request,
        ClaimsPrincipal user,
        BoardDbContext db,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        if (TextRules.Clean(request.Name, Limits.BoardName) is not { } name)
        {
            return Problems.Invalid($"A board name has 1 to {Limits.BoardName} characters.");
        }

        var board = new Board { Name = name, CreatedAt = time.GetUtcNow() };
        board.Members.Add(new BoardMember { UserId = user.Id(), Role = BoardRole.Owner });
        board.Labels.AddRange(DefaultLabels.Create());
        db.Boards.Add(board);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/boards/{board.Id}", new BoardSummary(board.Id, board.Name));
    }

    // Marked, not removed: the board and everything on it stay in the database.
    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> DeleteAsync(
        Guid boardId, ClaimsPrincipal user, BoardDbContext db, TimeProvider time,
        CancellationToken cancellationToken)
    {
        await using var board = await db.LockBoardAsync(boardId, user.Id(), cancellationToken);
        if (board is null)
        {
            return TypedResults.NotFound();
        }

        if (!BoardAccess.Allows(board.Role, BoardAction.DeleteBoard))
        {
            return Problems.Forbidden("Only the owner of the board can delete it.");
        }

        var row = await db.Boards.SingleAsync(b => b.Id == boardId, cancellationToken);
        row.DeletedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<BoardDetail>, NotFound>> GetAsync(
        Guid boardId, ClaimsPrincipal user, BoardDbContext db, CancellationToken cancellationToken)
    {
        // The board is read with several queries. In one snapshot they agree with each other; without
        // it, a card moved in between can come back without its checklist, and be saved that way.
        await using var snapshot = await db.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead, cancellationToken);
        var board = await db.Boards
            .VisibleTo(user.Id())
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists.Where(l => l.RemovedAt == null))
                .ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null))
                .ThenInclude(c => c.Checklist)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
            .AsSplitQuery()
            .AsNoTracking()
            .SingleOrDefaultAsync(b => b.Id == boardId, cancellationToken);

        return board is null ? TypedResults.NotFound() : TypedResults.Ok(board.ToDetail(user.Id()));
    }
}

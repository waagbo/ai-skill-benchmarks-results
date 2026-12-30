using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Features.Boards;

public static class BoardEndpoints
{
    public static void MapBoards(this RouteGroupBuilder api)
    {
        api.MapGet("/boards", ListAsync);
        api.MapPost("/boards", CreateAsync);
        api.MapGet("/boards/{boardId:guid}", GetAsync);
        api.MapDelete("/boards/{boardId:guid}", DeleteAsync);
    }

    private static async Task<Ok<BoardSummaryDto[]>> ListAsync(BoardAccess access, CancellationToken ct) =>
        TypedResults.Ok(await access.Boards
            .OrderBy(b => b.Name).ThenBy(b => b.Id)
            .Select(b => new BoardSummaryDto(b.Id, b.Name))
            .ToArrayAsync(ct));

    private static async Task<Results<Ok<BoardDto>, NotFound>> GetAsync(
        Guid boardId, BoardAccess access, CancellationToken ct)
    {
        var board = await access.Boards
            .Where(b => b.Id == boardId)
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists.Where(l => l.RemovedAt == null))
                .ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null))
                .ThenInclude(c => c.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
            .Include(b => b.Lists).ThenInclude(l => l.Cards)
                .ThenInclude(c => c.Checklist.Where(i => i.RemovedAt == null))
            .AsSplitQuery()
            .AsNoTracking()
            .SingleOrDefaultAsync(ct);

        return board is null ? TypedResults.NotFound() : TypedResults.Ok(board.ToDto(access.RoleOn(board)));
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult>> DeleteAsync(
        Guid boardId, BoardAccess access, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var board = await access.Boards.SingleOrDefaultAsync(b => b.Id == boardId, ct);
        if (board is null)
            return TypedResults.NotFound();
        if (!BoardPermissions.Allows(access.RoleOn(board), BoardAction.DeleteBoard))
            return TypedResults.Forbid();

        board.RemovedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<Created<BoardSummaryDto>, ValidationProblem>> CreateAsync(
        CreateBoardRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (TextRules.Required(request.Name, Limits.Name) is not { } name)
            return Validation.Problem(nameof(request.Name), "Enter a name of at most 200 characters.");

        var board = NewBoard.Create(name, access.UserId);
        db.Boards.Add(board);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/boards/{board.Id}", new BoardSummaryDto(board.Id, board.Name));
    }
}

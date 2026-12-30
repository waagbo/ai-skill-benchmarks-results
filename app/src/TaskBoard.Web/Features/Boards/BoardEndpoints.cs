using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

public static class BoardEndpoints
{
    public static void MapBoardEndpoints(this IEndpointRouteBuilder api)
    {
        var boards = api.MapGroup("/boards");
        boards.MapGet("/", ListAsync);
        boards.MapPost("/", CreateAsync);
        boards.MapGet("/{boardId:guid}", GetAsync);
        boards.MapDelete("/{boardId:guid}", DeleteAsync);
    }

    private static async Task<Ok<BoardSummaryDto[]>> ListAsync(BoardAccess access, CancellationToken ct) =>
        TypedResults.Ok(await access.Boards
            .OrderBy(board => board.CreatedAt)
            .Select(board => new BoardSummaryDto(board.Id, board.Name))
            .ToArrayAsync(ct));

    private static async Task<Results<Ok<BoardSummaryDto>, ValidationProblem>> CreateAsync(
        CreateBoardRequest request, BoardAccess access, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        if (TextRules.Required(request.Name, "Board name", TextRules.BoardName) is { } error)
        {
            return Validation.Problem(error, "name");
        }

        var board = new Board { Name = request.Name.Trim(), CreatedAt = time.GetUtcNow() };
        board.Members.Add(new Membership { UserId = access.UserId, Role = BoardRole.Owner });
        board.Labels.AddRange(Label.Starters());
        db.Boards.Add(board);
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new BoardSummaryDto(board.Id, board.Name));
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult>> DeleteAsync(
        Guid boardId, BoardAccess access, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        if (await access.RoleAsync(boardId, ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanDeleteBoard(role))
        {
            return TypedResults.Forbid();
        }

        // Marked only: the board and everything on it stays in the database.
        await db.Boards.Where(b => b.Id == boardId)
            .ExecuteUpdateAsync(set => set.SetProperty(b => b.DeletedAt, time.GetUtcNow()), ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<BoardDto>, NotFound>> GetAsync(
        Guid boardId, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.RoleAsync(boardId, ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(await BoardReader.ReadAsync(db, boardId, role, ct));
    }
}

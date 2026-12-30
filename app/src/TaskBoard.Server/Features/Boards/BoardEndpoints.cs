using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Auth;
using TaskBoard.Server.Features.Labels;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Members;

namespace TaskBoard.Server.Features.Boards;

public static class BoardEndpoints
{
    public static void MapBoardEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/boards", GetBoards);
        routes.MapPost("/api/boards", CreateBoard);
        var board = routes.MapBoardGroup();
        board.MapGet("", GetBoard);
        board.MapDelete("", DeleteBoard).RequireOwner();
    }

    private static async Task<IResult> GetBoards(ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = principal.UserId();
        return Results.Ok(await db.Set<Board>()
            .Where(b => !b.IsDeleted && b.Members.Any(m => m.UserId == userId))
            .OrderBy(b => b.Name).ThenBy(b => b.Id)
            .Select(b => new BoardSummary(b.Id, b.Name))
            .ToListAsync());
    }

    private static async Task<IResult> CreateBoard(CreateBoardRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (BoardName.Error(request.Name) is { } error)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = [error] });

        var board = NewBoard.Add(db, request.Name.Trim(), principal.UserId());
        await db.SaveChangesAsync();
        return Results.Created($"/api/boards/{board.Id}", new BoardSummary(board.Id, board.Name));
    }

    private static async Task<IResult> DeleteBoard(Guid boardId, AppDbContext db)
    {
        (await db.Set<Board>().SingleAsync(b => b.Id == boardId)).IsDeleted = true;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> GetBoard(Guid boardId, AppDbContext db)
    {
        var board = await db.Set<Board>().SingleAsync(b => b.Id == boardId);
        var members = await db.Set<BoardMember>()
            .Where(m => m.BoardId == boardId)
            .Join(db.Users, m => m.UserId, u => u.Id, (_, u) => u)
            .OrderByDescending(u => u.Id == board.OwnerId).ThenBy(u => u.Name)
            .Select(u => new MemberInfo(u.Id, u.Name, u.Id == board.OwnerId))
            .ToListAsync();

        return Results.Ok(new BoardDetails
        {
            Id = board.Id,
            Name = board.Name,
            Members = members,
            Labels = await db.LabelsOfAsync(boardId),
            Lists = await db.ListsOfAsync(boardId),
        });
    }
}

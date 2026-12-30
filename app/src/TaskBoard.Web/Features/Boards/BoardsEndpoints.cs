using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;
using TaskBoard.Web.Data;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Boards;

/// <summary>The overview: the User's Boards and creating one.</summary>
internal sealed class BoardsEndpoints : IEndpointModule
{
    public void Map(ApiRoutes routes)
    {
        routes.Api.MapGet("/boards", List);
        routes.Api.MapPost("/boards", Create);
    }

    private static async Task<List<BoardSummary>> List(ClaimsPrincipal user, AppDbContext db)
    {
        var userId = user.UserId();
        return await db.Memberships
            .Where(m => m.UserId == userId && !m.Board.IsDeleted)
            .OrderBy(m => m.Board.Name).ThenBy(m => m.BoardId)
            .Select(m => new BoardSummary(m.BoardId, m.Board.Name, m.Role))
            .ToListAsync();
    }

    private static async Task<IResult> Create(CreateBoardRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        if (!Names.TryNormalize(request.Name, Limits.BoardName, out var name))
        {
            return Refusals.Invalid("name", $"A board needs a name of at most {Limits.BoardName} characters.");
        }

        var board = NewBoard.Create(name, user.UserId());
        db.Boards.Add(board);
        await db.SaveChangesAsync();
        return Results.Created($"/api/boards/{board.Id}", new BoardSummary(board.Id, board.Name, BoardRole.Owner));
    }
}

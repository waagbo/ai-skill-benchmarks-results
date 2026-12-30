using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

internal static class BoardEndpoints
{
    /// <summary>The overview, and creating a board.</summary>
    public static void MapBoards(this IEndpointRouteBuilder boards)
    {
        boards.MapGet("/", async (ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellation) =>
        {
            var userId = principal.GetUserId();
            return await db.Boards
                .AsNoTracking()
                .AsSplitQuery()
                .Where(b => b.Members.Any(m => m.UserId == userId))
                .OrderBy(b => b.CreatedAt)
                .ThenBy(b => b.Id)
                .Select(b => new BoardSummaryDto(
                    b.Id,
                    b.Name,
                    b.Members.Single(m => m.UserId == userId).Role,
                    b.Members
                        .OrderBy(m => m.Role != BoardRole.Owner)
                        .ThenBy(m => m.User.DisplayName)
                        .Select(m => new MemberDto(m.UserId, m.User.DisplayName, m.User.Email!, m.User.Color, m.Role))
                        .ToList()))
                .ToListAsync(cancellation);
        });

        boards.MapPost("/", async (
            CreateBoardRequest request, ClaimsPrincipal principal, AppDbContext db, TimeProvider time) =>
        {
            if (!Input.TryClean(request.Name, Limits.BoardName, out var name))
            {
                return Input.Invalid("A board name", Limits.BoardName);
            }

            var board = new Board { Name = name, CreatedAt = time.GetUtcNow() };
            board.Members.Add(new BoardMember { UserId = principal.GetUserId(), Role = BoardRole.Owner });
            board.Labels.AddRange(DefaultLabels.Create());
            db.Boards.Add(board);
            await db.SaveChangesAsync();

            return Results.Created($"/api/boards/{board.Id}", new CreatedBoardDto(board.Id));
        });
    }

    /// <summary>One board. The group has already checked membership.</summary>
    public static void MapBoard(this IEndpointRouteBuilder board)
    {
        board.MapGet("/", (Guid boardId, AppDbContext db, HttpContext http) => BoardReader.ReadAsync(db, boardId, http));

        board.MapDelete("/", async (Guid boardId, AppDbContext db) =>
        {
            // The database removes the lists, cards, labels and memberships with it.
            await db.Boards.Where(b => b.Id == boardId).ExecuteDeleteAsync();
            return Results.NoContent();
        }).AddEndpointFilter<OwnerOnlyFilter>();
    }
}

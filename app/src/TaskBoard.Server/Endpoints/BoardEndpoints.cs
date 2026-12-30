using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

public static class BoardEndpoints
{
    public static void MapBoards(this IEndpointRouteBuilder api)
    {
        var boards = api.MapGroup("/boards");

        boards.MapGet("/", async (ClaimsPrincipal user, AppDbContext db) =>
        {
            var userId = user.UserId();
            return await db.Boards
                .Where(b => b.Members.Any(m => m.UserId == userId))
                .OrderBy(b => b.CreatedAt)
                .Select(b => new BoardSummaryDto(b.Id, b.Name, b.OwnerId == userId))
                .ToListAsync();
        });

        boards.MapPost("/", async (CreateBoardRequest request, ClaimsPrincipal user, AppDbContext db) =>
        {
            if (BoardChange.Name(request.Name, Limits.BoardName) is not { } name)
            {
                return BoardChange.Invalid($"A board needs a name of at most {Limits.BoardName} characters.");
            }

            var userId = user.UserId();
            var board = new Board
            {
                Name = name,
                OwnerId = userId,
                CreatedAt = DateTimeOffset.UtcNow,
                Members = [new BoardMember { UserId = userId }],
            };
            db.Boards.Add(board);
            await db.SaveChangesAsync();
            return Results.Created($"/api/boards/{board.Id}", new BoardSummaryDto(board.Id, board.Name, true));
        });

        boards.MapGet("/{boardId:guid}", async (Guid boardId, ClaimsPrincipal user, AppDbContext db) =>
        {
            var userId = user.UserId();
            var board = await db.Boards
                .AsNoTracking()
                .AsSplitQuery()
                .Include(b => b.Members).ThenInclude(m => m.User)
                .Include(b => b.Labels)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Labels)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Checklist)
                .SingleOrDefaultAsync(b => b.Id == boardId && b.Members.Any(m => m.UserId == userId));
            return board is null ? Results.NotFound() : Results.Ok(ToDto(board));
        });

        boards.MapDelete("/{boardId:guid}", (Guid boardId, ClaimsPrincipal user, AppDbContext db, ILogger<Board> log) =>
            db.ChangeBoardAsync(boardId, user, board =>
            {
                if (board.OwnerId != user.UserId())
                {
                    return Task.FromResult(Results.Problem("Only the owner can delete the board.", statusCode: StatusCodes.Status403Forbidden));
                }

                db.Boards.Remove(board);
                log.LogInformation("User {UserId} deletes board {BoardId}", user.UserId(), board.Id);
                return Task.FromResult(Results.NoContent());
            }));
    }

    private static BoardDto ToDto(Board board) => new(
        board.Id,
        board.Name,
        board.OwnerId,
        [.. board.Members
            .Select(m => new PersonDto(m.UserId, m.User.DisplayName, m.User.Email!))
            .OrderBy(p => p.Name)],
        [.. board.Labels.OrderBy(l => l.Name).Select(l => new LabelDto(l.Id, l.Name, l.Color))],
        [.. board.Lists.OrderBy(l => l.Position).Select(l => new ListDto(
            l.Id,
            l.Name,
            [.. l.Cards.OrderBy(c => c.Position).Select(c => new CardDto(
                c.Id,
                c.Version,
                c.Title,
                c.Description,
                c.DueDate,
                [.. c.Labels.OrderBy(x => x.Name).Select(x => x.Id)],
                [.. c.Assignees.OrderBy(x => x.DisplayName).Select(x => x.Id)],
                [.. c.Checklist.OrderBy(x => x.Position).Select(x => new ChecklistItemDto(x.Text, x.Done))]))]))]);
}

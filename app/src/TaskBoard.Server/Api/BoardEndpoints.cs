using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

public static class BoardEndpoints
{
    public static void MapBoardEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/boards", async (AppDbContext db, ClaimsPrincipal principal) =>
        {
            var userId = principal.UserId();
            var boards = await db.Boards
                .Where(b => b.DeletedAt == null && b.Members.Any(m => m.UserId == userId))
                .Select(b => new BoardSummaryDto(b.Id, b.Name))
                .ToListAsync();
            return boards.OrderBy(b => b.Name, StringComparer.InvariantCultureIgnoreCase);
        });

        api.MapPost("/boards", async (NameRequest request, AppDbContext db, ClaimsPrincipal principal) =>
        {
            if (Input.Required(request.Name, Limits.Name, "A board name", out var name) is { } invalid)
            {
                return invalid;
            }

            var userId = principal.UserId();
            var board = new Board { Id = Guid.CreateVersion7(), Name = name, OwnerId = userId };
            board.Members.Add(new Membership { UserId = userId });
            db.Boards.Add(board);
            await db.SaveChangesAsync();
            return Results.Ok(new BoardSummaryDto(board.Id, board.Name));
        });

        api.MapGet("/boards/{boardId:guid}", (Guid boardId, BoardAccess access, AppDbContext db) =>
            access.Read(boardId, async (board, userId) => Results.Ok(await Load(db, board, userId))));

        api.MapDelete("/boards/{boardId:guid}", (Guid boardId, BoardAccess access, TimeProvider clock) =>
            access.Change(boardId, board =>
            {
                board.DeletedAt = clock.GetUtcNow();
                return Task.FromResult(Results.NoContent());
            }, ownerOnly: true));
    }

    private static async Task<BoardDto> Load(AppDbContext db, Board board, Guid userId)
    {
        var members = await db.Memberships.AsNoTracking()
            .Where(m => m.BoardId == board.Id)
            .OrderByDescending(m => m.UserId == board.OwnerId).ThenBy(m => m.User.Name)
            .Select(m => new MemberDto(m.UserId, m.User.Name, m.UserId == board.OwnerId))
            .ToListAsync();
        var labels = (await db.Labels.AsNoTracking()
                .Where(l => l.BoardId == board.Id)
                .Select(l => new LabelDto(l.Id, l.Name, l.Color))
                .ToListAsync())
            .OrderBy(l => l.Name, StringComparer.InvariantCultureIgnoreCase)
            .ToList();
        var lists = await db.Lists.AsNoTracking()
            .Where(l => l.BoardId == board.Id && l.RemovedAt == null)
            .OrderBy(l => l.Position)
            .Select(l => new ListDto(l.Id, l.Name, l.Cards
                .Where(c => c.ArchivedAt == null)
                .OrderBy(c => c.Position)
                .Select(c => new CardSummaryDto(
                    c.Id,
                    c.Title,
                    c.Description,
                    c.DueDate,
                    c.Labels.OrderBy(x => x.Position).Select(x => x.LabelId).ToList(),
                    c.Assignees.OrderBy(x => x.Position).Select(x => x.UserId).ToList(),
                    c.Checklist.Count(i => i.Done),
                    c.Checklist.Count,
                    c.PlaceVersion))
                .ToList()))
            .AsSplitQuery()
            .ToListAsync();
        return new BoardDto(board.Id, board.Name, board.OwnerId == userId, members, labels, lists);
    }
}

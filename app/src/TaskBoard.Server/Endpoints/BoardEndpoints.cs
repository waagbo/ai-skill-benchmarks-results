using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;
using static TaskBoard.Server.Endpoints.EndpointHelpers;

namespace TaskBoard.Server.Endpoints;

public static class BoardEndpoints
{
    public static void MapBoards(this RouteGroupBuilder api)
    {
        var boards = api.MapGroup("/boards");

        boards.MapGet("/", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            var userId = principal.UserId();
            var result = await db.Boards
                .Where(b => b.Members.Any(m => m.UserId == userId))
                .OrderBy(b => b.CreatedAt)
                .Include(b => b.Members).ThenInclude(m => m.User)
                .AsNoTracking()
                .ToListAsync();

            return result.Select(b => new BoardSummaryDto(b.Id, b.Name, Members(b)));
        });

        boards.MapPost("/", async (NameRequest request, ClaimsPrincipal principal, AppDbContext db) =>
        {
            if (Clean(request.Name, Limits.Name) is not { } name)
            {
                return InvalidName("A board name");
            }

            var board = new Board
            {
                Name = name,
                CreatedAt = DateTimeOffset.UtcNow,
                Members = [new() { UserId = principal.UserId(), IsOwner = true }],
                Labels = DefaultLabels.Create(),
            };
            db.Boards.Add(board);
            await db.SaveChangesAsync();
            return Results.Created($"/api/boards/{board.Id}", new BoardSummaryDto(board.Id, board.Name, []));
        });

        // People who are not members get 404, so that they cannot tell which boards exist.
        boards.MapGet("/{boardId:guid}", async (Guid boardId, ClaimsPrincipal principal, AppDbContext db) =>
        {
            if (await db.MembershipAsync(boardId, principal) is not { } membership)
            {
                return Results.NotFound();
            }

            var board = await db.Boards
                .Include(b => b.Members).ThenInclude(m => m.User)
                .Include(b => b.Labels)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Labels)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Checklist)
                .AsSplitQuery()
                .AsNoTracking()
                .SingleAsync(b => b.Id == boardId);

            return Results.Ok(new BoardDto(
                board.Id,
                board.Name,
                membership.IsOwner,
                Members(board),
                [.. board.Labels.OrderBy(l => l.Name).Select(l => new LabelDto(l.Id, l.Name, l.Color))],
                [.. board.Lists.OrderBy(l => l.Position).Select(l => new ListDto(
                    l.Id, l.Name, [.. l.Cards.OrderBy(c => c.Position).Select(c => c.ToDto())]))]));
        });
    }

    private static List<UserDto> Members(Board board) =>
        [.. board.Members
            .OrderBy(m => m.User.DisplayName)
            .Select(m => new UserDto(m.UserId, m.User.Email!, m.User.DisplayName))];
}

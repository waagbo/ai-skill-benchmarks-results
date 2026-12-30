using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

public static class BoardApi
{
    public static void MapBoards(this WebApplication app)
    {
        var boards = app.MapGroup("/api/boards");

        boards.MapGet("/", async (ClaimsPrincipal user, BoardDb db) =>
        {
            var userId = user.Id();
            return await db.Members
                .Where(m => m.UserId == userId && m.Board.DeletedAt == null)
                .OrderBy(m => m.Board.Name).ThenBy(m => m.Board.CreatedAt)
                .Select(m => new BoardSummaryDto(m.BoardId, m.Board.Name, m.Role))
                .ToListAsync();
        });

        boards.MapPost("/", async (NameRequest request, ClaimsPrincipal user, BoardDb db) =>
        {
            if (Rules.CheckText(request.Name, "Name", Limits.Name) is { } error) return Problems.Invalid(error);
            var board = new Board
            {
                Name = request.Name.Trim(),
                CreatedAt = DateTimeOffset.UtcNow,
                Labels = Seed.DefaultLabels(),
                Members = [new() { UserId = user.Id(), Role = BoardRole.Owner }],
            };
            db.Boards.Add(board);
            await db.SaveChangesAsync();
            return Results.Ok(new CreatedResponse(board.Id));
        });

        boards.MapGet("/{boardId:guid}", Read);

        boards.MapDelete("/{boardId:guid}", (Guid boardId, ClaimsPrincipal user, BoardChanges changes) =>
            changes.Run(boardId, user, async db =>
            {
                (await db.Boards.SingleAsync(b => b.Id == boardId)).DeletedAt = DateTimeOffset.UtcNow;
                return Results.NoContent();
            }, ownerOnly: true));
    }

    private static async Task<IResult> Read(Guid boardId, ClaimsPrincipal user, BoardDb db)
    {
        // The board is read in several queries. This isolation level makes them see one state.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        var userId = user.Id();
        var mine = await db.Members.AsNoTracking().SingleOrDefaultAsync(
            m => m.BoardId == boardId && m.UserId == userId && m.Board.DeletedAt == null);
        if (mine is null) return Problems.NotFound("The board");

        var board = await db.Boards.AsNoTracking().SingleAsync(b => b.Id == boardId);
        var members = await db.Members.Where(m => m.BoardId == boardId)
            .OrderBy(m => m.Role).ThenBy(m => m.User.Name)
            .Select(m => new MemberDto(m.UserId, m.User.Name, m.User.Email!, m.Role))
            .ToListAsync();
        var labels = await db.Labels.Where(l => l.BoardId == boardId)
            .OrderBy(l => l.Name)
            .Select(l => new LabelDto(l.Id, l.Name, l.Colour))
            .ToListAsync();
        var lists = await db.Lists.AsNoTracking().AsSplitQuery()
            .Where(l => l.BoardId == boardId)
            .Include(l => l.Cards.Where(c => c.ArchivedAt == null)).ThenInclude(c => c.Checklist)
            .Include(l => l.Cards).ThenInclude(c => c.Labels)
            .Include(l => l.Cards).ThenInclude(c => c.Assignees)
            .OrderBy(l => l.Position)
            .ToListAsync();

        // Someone who was removed stays stored on their cards, but is not shown.
        var memberOrder = members.Select(m => m.UserId).ToList();
        return Results.Ok(new BoardDto(board.Id, board.Name, mine.Role, members, labels,
            [.. lists.Select(l => new ListDto(l.Id, l.Name,
                [.. l.Cards.OrderBy(c => c.Position).Select(c => new CardDto(
                    c.Id, c.ListId, c.Title, c.Description, c.DueDate, c.Version,
                    [.. labels.Where(x => c.Labels.Any(cl => cl.LabelId == x.Id)).Select(x => x.Id)],
                    [.. memberOrder.Where(id => c.Assignees.Any(a => a.UserId == id))],
                    [.. c.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Text, i.Done))]))]))]));
    }
}

using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Security;
using TaskBoard.Shared;

namespace TaskBoard.Server.Boards;

public static class BoardEndpoints
{
    public static void MapBoardEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/boards", ListBoardsAsync);
        api.MapPost("/boards", CreateBoardAsync);

        // Everything below a board is for its members only.
        var board = api.MapGroup("/boards/{boardId:guid}").RequireBoardMember();
        board.MapGet("", GetBoardAsync);
        board.MapDelete("", DeleteBoardAsync).RequireBoardOwner();

        board.MapMemberEndpoints();
        board.MapListEndpoints();
        board.MapCardEndpoints();
        board.MapLabelEndpoints();
    }

    private static async Task<IResult> ListBoardsAsync(HttpContext context, AppDbContext db)
    {
        var userId = context.User.GetUserId();
        var boards = await db.Boards
            .Where(b => b.Members.Any(m => m.UserId == userId))
            .OrderBy(b => b.CreatedAt)
            .Select(b => new BoardSummaryDto(b.Id, b.Name, b.Members.Single(m => m.UserId == userId).Role))
            .ToListAsync(context.RequestAborted);
        return Results.Ok(boards);
    }

    private static async Task<IResult> CreateBoardAsync(NameRequest request, HttpContext context, AppDbContext db)
    {
        if (Validation.CheckText(request.Name, Limits.BoardName, "name", "a name for the board", out var name) is { } invalid)
        {
            return invalid;
        }

        var board = new Board { Id = Guid.CreateVersion7(), Name = name, CreatedAt = DateTimeOffset.UtcNow };
        board.Members.Add(new BoardMember { UserId = context.User.GetUserId(), Role = BoardRole.Owner });
        db.Boards.Add(board);
        await db.SaveChangesAsync();

        return Results.Created($"/api/boards/{board.Id}", new BoardSummaryDto(board.Id, board.Name, BoardRole.Owner));
    }

    private static async Task<IResult> GetBoardAsync(Guid boardId, HttpContext context, AppDbContext db)
    {
        // Only what the board screen shows: of a checklist just the counts, not the texts.
        var board = await db.Boards
            .Where(b => b.Id == boardId)
            .Select(b => new
            {
                b.Id,
                b.Name,
                Members = b.Members.Select(m => new { m.UserId, m.User.Email, m.User.DisplayName, m.Role }).ToList(),
                Labels = b.Labels.Select(l => new { l.Id, l.Name, l.Colour }).ToList(),
                Lists = b.Lists.OrderBy(l => l.Position).Select(l => new
                {
                    l.Id,
                    l.Name,
                    Cards = l.Cards.OrderBy(c => c.Position).Select(c => new CardDto(
                        c.Id,
                        c.Title,
                        c.Description,
                        c.DueDate,
                        c.Checklist.Count(i => i.IsDone),
                        c.Checklist.Count,
                        c.Labels.OrderBy(x => x.Position).Select(x => x.LabelId).ToList(),
                        c.Assignees.Select(a => a.UserId).ToList())).ToList(),
                }).ToList(),
            })
            .AsSplitQuery()
            .SingleOrDefaultAsync(context.RequestAborted);
        if (board is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(new BoardDto(
            board.Id,
            board.Name,
            context.GetBoardRole(),
            [.. board.Members
                .OrderByDescending(m => m.Role)
                .ThenBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase)
                .Select(m => new MemberDto(m.UserId, m.Email!, m.DisplayName, m.Role))],
            [.. board.Labels
                .OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase)
                .Select(l => new LabelDto(l.Id, l.Name, l.Colour))],
            [.. board.Lists.Select(l => new ListDto(l.Id, l.Name, l.Cards))]));
    }

    private static async Task<IResult> DeleteBoardAsync(Guid boardId, AppDbContext db)
    {
        // The database removes the lists, cards, labels and memberships with the board.
        await db.Boards.Where(b => b.Id == boardId).ExecuteDeleteAsync();
        return Results.NoContent();
    }
}

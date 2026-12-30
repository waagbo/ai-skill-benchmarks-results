using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Data;
using TaskBoard.Data.Entities;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

internal static class BoardEndpoints
{
    public static void MapBoardEndpoints(this RouteGroupBuilder api)
    {
        var boards = api.MapGroup("/boards");
        boards.MapGet("/", ListBoardsAsync);
        boards.MapPost("/", CreateBoardAsync);

        // Everything about one board goes in this group, which lets members in only.
        var board = boards.MapGroup("/{boardId:guid}").AddEndpointFilter(BoardAccess.RequireMemberAsync);
        board.MapGet("/", GetBoardAsync);
        board.MapDelete("/", DeleteBoardAsync).AddEndpointFilter(BoardAccess.RequireOwnerAsync);
        board.MapMemberEndpoints();
        board.MapLabelEndpoints();
        board.MapListEndpoints();
        board.MapCardEndpoints();
    }

    private static async Task<IResult> ListBoardsAsync(
        ClaimsPrincipal user,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        var boards = await db.BoardMembers
            .Where(m => m.UserId == userId && m.RemovedAt == null && m.Board.DeletedAt == null)
            .OrderBy(m => m.Board.Name).ThenBy(m => m.BoardId)
            .Select(m => new BoardSummary(m.BoardId, m.Board.Name, m.Role))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(boards);
    }

    private static async Task<IResult> CreateBoardAsync(
        CreateBoardRequest request,
        ClaimsPrincipal user,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var board = new Board { Name = request.Name.Trim() };
        board.Members.Add(new BoardMember { UserId = user.GetUserId(), Role = BoardRole.Owner });
        board.Labels.AddRange(Label.CreateDefaults());
        db.Boards.Add(board);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/boards/{board.Id}", new BoardSummary(board.Id, board.Name, BoardRole.Owner));
    }

    private static async Task<IResult> GetBoardAsync(
        Guid boardId,
        ClaimsPrincipal user,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var board = await db.Boards
            .Where(b => b.Id == boardId)
            .Select(b => new
            {
                b.Name,
                Members = b.Members
                    .Where(m => m.RemovedAt == null)
                    .OrderBy(m => m.Role == BoardRole.Owner ? 0 : 1).ThenBy(m => m.User.DisplayName)
                    .Select(m => new MemberInfo(m.UserId, m.User.DisplayName, m.User.Email!, m.Role))
                    .ToList(),
                Labels = b.Labels
                    .OrderBy(l => l.Name)
                    .Select(l => new LabelInfo(l.Id, l.Name, l.Color))
                    .ToList(),
                Lists = b.Lists
                    .OrderBy(l => l.Position).ThenBy(l => l.Id)
                    .Select(l => new ListDetails(
                        l.Id,
                        l.Name,
                        l.Cards
                            .Where(c => c.ArchivedAt == null)
                            .OrderBy(c => c.Position).ThenBy(c => c.Id)
                            .Select(c => new CardSummary(
                                c.Id,
                                c.Title,
                                c.Description,
                                c.DueDate,
                                c.Labels.OrderBy(cl => cl.Position).Select(cl => cl.LabelId).ToList(),
                                c.Assignees
                                    .Where(a => a.Member.RemovedAt == null)
                                    .OrderBy(a => a.Member.User.DisplayName)
                                    .Select(a => a.UserId)
                                    .ToList(),
                                c.Checklist.Count(i => i.RemovedAt == null && i.IsDone),
                                c.Checklist.Count(i => i.RemovedAt == null)))
                            .ToList()))
                    .ToList(),
            })
            .AsSplitQuery()
            .SingleAsync(cancellationToken);

        // The owner can have removed the user since the check of the membership.
        var userId = user.GetUserId();
        if (board.Members.Find(m => m.UserId == userId) is not { } member)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(new BoardDetails(
            boardId,
            board.Name,
            member.Role,
            board.Members,
            board.Labels,
            board.Lists));
    }

    private static async Task<IResult> DeleteBoardAsync(
        Guid boardId,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var board = await db.Boards.SingleAsync(b => b.Id == boardId, cancellationToken);
        board.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }
}

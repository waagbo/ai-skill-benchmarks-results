using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Rules;

namespace TaskBoard.Web.Endpoints;

public static class BoardEndpoints
{
    public static void MapBoardEndpoints(this IEndpointRouteBuilder api)
    {
        var boards = api.MapGroup("/boards");

        boards.MapGet("", async (ClaimsPrincipal principal, AppDbContext db) =>
            Results.Ok(await BoardQueries.ListAsync(db, principal.GetUserId())));

        boards.MapPost("", CreateBoardAsync);

        var board = boards.MapGroup("/{boardId:guid}");

        board.MapGet("", async (Guid boardId, ClaimsPrincipal principal, AppDbContext db) =>
            await BoardQueries.LoadAsync(db, boardId, principal.GetUserId()) is { } dto
                ? Results.Ok(dto)
                : Results.NotFound());

        board.MapDelete("", async (Guid boardId, ClaimsPrincipal principal, AppDbContext db) =>
            await InBoardAsync(db, boardId, principal, async membership =>
            {
                if (Permissions.DeleteBoard(membership.Role) is { } error)
                {
                    return error;
                }

                var entity = await db.Boards.SingleAsync(b => b.Id == boardId);
                entity.DeletedAt = DateTimeOffset.UtcNow;
                return null;
            }) ?? Results.NoContent());

        board.MapListEndpoints();
        board.MapCardEndpoints();
        board.MapLabelEndpoints();
        board.MapMemberEndpoints();
    }

    /// <summary>
    /// Makes a change to an existing board and answers with the board as it is afterwards.
    /// </summary>
    /// <param name="change">Returns null on success, or the rule that forbids the change.</param>
    public static async Task<IResult> ChangeBoardAsync(
        AppDbContext db,
        Guid boardId,
        ClaimsPrincipal principal,
        Func<BoardMember, Task<RuleError?>> change)
    {
        if (await InBoardAsync(db, boardId, principal, change) is { } failure)
        {
            return failure;
        }

        return await BoardQueries.LoadAsync(db, boardId, principal.GetUserId()) is { } dto
            ? Results.Ok(dto)
            : Results.NotFound();
    }

    public static IResult ToResult(this RuleError error) => Results.Problem(error.Message, statusCode: error.Failure switch
    {
        RuleFailure.Forbidden => StatusCodes.Status403Forbidden,
        RuleFailure.NotFound => StatusCodes.Status404NotFound,
        RuleFailure.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest,
    });

    /// <summary>
    /// Every change to an existing board goes through here. It checks that the user is a member and
    /// makes the writes to one board take turns, so that the rules see the board as it is.
    /// </summary>
    /// <returns>Null when the change was saved. Otherwise the answer to give; nothing was saved.</returns>
    private static async Task<IResult?> InBoardAsync(
        AppDbContext db,
        Guid boardId,
        ClaimsPrincipal principal,
        Func<BoardMember, Task<RuleError?>> change)
    {
        var userId = principal.GetUserId();

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""");

        var membership = await db.BoardMembers.SingleOrDefaultAsync(m =>
            m.BoardId == boardId && m.UserId == userId && db.Boards.Any(b => b.Id == boardId && b.DeletedAt == null));
        if (membership is null)
        {
            // The same answer as for a board that does not exist, so that ids cannot be probed.
            return Results.NotFound();
        }

        if (await change(membership) is { } error)
        {
            return error.ToResult();
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }

    private static async Task<IResult> CreateBoardAsync(CreateBoardRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (TextRules.Require(request.Name, "A board name", Limits.BoardName, out var name) is { } error)
        {
            return error.ToResult();
        }

        var board = new Board { Name = name, CreatedAt = DateTimeOffset.UtcNow };
        board.Members.Add(new BoardMember { UserId = principal.GetUserId(), Role = BoardRole.Owner, AddedAt = board.CreatedAt });
        board.Labels.AddRange(DefaultLabels.Create());
        db.Boards.Add(board);
        await db.SaveChangesAsync();

        return Results.Created($"/api/boards/{board.Id}", await BoardQueries.LoadAsync(db, board.Id, principal.GetUserId()));
    }
}

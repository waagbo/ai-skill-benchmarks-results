using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

internal static class BoardOverviewEndpoints
{
    public static void MapBoardOverview(this IEndpointRouteBuilder api)
    {
        api.MapGet("/boards", ListAsync);
        api.MapPost("/boards", CreateAsync);
    }

    private static async Task<Ok<List<BoardSummary>>> ListAsync(ClaimsPrincipal user, BoardDbContext db, CancellationToken ct) =>
        TypedResults.Ok(await db.Boards.VisibleTo(user.GetUserId())
            .OrderBy(b => b.CreatedAt).ThenBy(b => b.Id)
            .Select(b => new BoardSummary(b.Id, b.Name))
            .ToListAsync(ct));

    private static async Task<Results<Created<BoardSummary>, ProblemHttpResult>> CreateAsync(
        CreateBoardRequest request, ClaimsPrincipal user, BoardDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (TextRules.Required(request.Name, TextLimits.BoardName) is not { } name)
            return Problems.Invalid($"A board needs a name of at most {TextLimits.BoardName} characters.");

        var now = clock.GetUtcNow();
        var board = new Board { Id = Guid.CreateVersion7(), Name = name, OwnerId = user.GetUserId(), CreatedAt = now };
        board.Members.Add(new BoardMember { UserId = board.OwnerId, AddedAt = now });
        board.Labels.AddRange(DefaultLabels.Create());
        db.Boards.Add(board);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/api/boards/{board.Id}", new BoardSummary(board.Id, board.Name));
    }
}

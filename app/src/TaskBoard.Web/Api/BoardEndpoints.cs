using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class BoardEndpoints
{
    public static void MapBoards(this IEndpointRouteBuilder api)
    {
        api.MapGet("/boards", OverviewAsync);
        api.MapPost("/boards", CreateAsync);

        var board = api.MapGroup("/boards/{boardId:guid}");
        board.MapGet("/", ReadAsync);
        board.MapDelete("/", (Guid boardId, ClaimsPrincipal user, BoardGate gate, TimeProvider clock, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), found =>
            {
                found.DeletedAt ??= clock.GetUtcNow();
                return Task.FromResult<IResult?>(null);
            }, cancel, ownerOnly: true, alsoDeleted: true));
        board.MapPost("/restore", (Guid boardId, ClaimsPrincipal user, BoardGate gate, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), found =>
            {
                found.DeletedAt = null;
                return Task.FromResult<IResult?>(null);
            }, cancel, ownerOnly: true, alsoDeleted: true));
    }

    private static async Task<IResult> OverviewAsync(ClaimsPrincipal user, AppDbContext db, CancellationToken cancel)
    {
        var userId = user.UserId();
        var boards = await db.Boards
            .Where(b => db.Members.Any(m => m.BoardId == b.Id && m.UserId == userId))
            .Where(b => b.DeletedAt == null || b.OwnerId == userId)
            .OrderBy(b => b.Name).ThenBy(b => b.Id)
            .ToListAsync(cancel);
        List<BoardSummary> Summaries(bool deleted) =>
            [.. boards.Where(b => (b.DeletedAt is not null) == deleted).Select(b => new BoardSummary(b.Id, b.Name))];
        return Results.Ok(new OverviewDto(Summaries(false), Summaries(true)));
    }

    private static async Task<IResult> CreateAsync(CreateBoardRequest request, ClaimsPrincipal user, AppDbContext db, CancellationToken cancel)
    {
        if (Text.Name(request.Name, Limits.BoardName) is not { } name || request.Id == Guid.Empty)
        {
            return Refusals.Invalid($"A board name has 1 to {Limits.BoardName} characters.");
        }

        var userId = user.UserId();
        if (await db.Boards.FindAsync([request.Id], cancel) is { } existing)
        {
            // The same request again: the answer to the first one was lost.
            return existing.OwnerId == userId ? Results.NoContent() : Refusals.Invalid("That id is taken.");
        }

        db.Boards.Add(new Board { Id = request.Id, Name = name, OwnerId = userId });
        db.Members.Add(new BoardMember { BoardId = request.Id, UserId = userId });
        await db.SaveChangesAsync(cancel);
        return Results.NoContent();
    }

    private static Task<IResult> ReadAsync(Guid boardId, ClaimsPrincipal user, BoardGate gate, AppDbContext db, CancellationToken cancel)
    {
        var userId = user.UserId();
        return gate.ReadAsync(boardId, userId, async board =>
        {
            var members = await db.Members.Where(m => m.BoardId == board.Id)
                .OrderBy(m => m.User.Name).ThenBy(m => m.UserId)
                .Select(m => new MemberDto(m.UserId, m.User.Name, m.UserId == board.OwnerId))
                .ToListAsync(cancel);
            var labels = await db.Labels.Where(l => l.BoardId == board.Id).OrderBy(l => l.NormalizedName)
                .Select(l => new LabelDto(l.Id, l.Name, l.Color))
                .ToListAsync(cancel);
            var lists = await db.Lists.Where(l => l.BoardId == board.Id && l.RemovedAt == null).OrderBy(l => l.Position).ToListAsync(cancel);
            var cards = await BoardCards.LoadAsync(db, board.Id, cancel);
            return new BoardDto(board.Id, board.Name, board.OwnerId == userId, members, labels,
                [.. lists.Select(l => new ListDto(l.Id, l.Name, [.. cards[l.Id]]))]);
        }, cancel);
    }
}

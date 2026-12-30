using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

public static class BoardEndpoints
{
    public static void MapBoardEndpoints(this RouteGroupBuilder api)
    {
        var boards = api.MapGroup("/boards");
        boards.MapGet("/", ListAsync);
        boards.MapGet("/{boardId:guid}", ShowAsync);
        boards.MapPost("/", CreateAsync);
        boards.MapDelete("/{boardId:guid}", DeleteAsync);
    }

    // A deleted board stays in the database and answers like one that never was.
    private static Task<IResult> DeleteAsync(
        Guid boardId, ClaimsPrincipal user, AppDbContext db, TimeProvider time, CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), board =>
        {
            if (board.OwnerId != user.UserId())
            {
                return Task.FromResult(Refusals.OwnerOnly());
            }

            board.DeletedAt = time.GetUtcNow();
            return Task.FromResult(Results.NoContent());
        }, cancellation);

    private static async Task<IResult> CreateAsync(
        CreateBoardRequest request, ClaimsPrincipal user, AppDbContext db, CancellationToken cancellation)
    {
        if (TextRules.CheckBoardName(request.Name) is { } problem)
        {
            return Problems.Invalid(problem);
        }

        var userId = user.UserId();
        var board = new Board { Id = Guid.CreateVersion7(), Name = request.Name.Trim(), OwnerId = userId };
        board.Members.Add(new BoardMember { UserId = userId });
        db.Boards.Add(board);
        await db.SaveChangesAsync(cancellation);
        return Results.Created($"/api/boards/{board.Id}", new CreatedDto(board.Id));
    }

    private static async Task<List<BoardSummaryDto>> ListAsync(
        ClaimsPrincipal user, AppDbContext db, CancellationToken cancellation) =>
        await db.Boards.ReachableBy(user.UserId())
            .OrderBy(b => b.Name.ToLower()).ThenBy(b => b.Id)
            .Select(b => new BoardSummaryDto(b.Id, b.Name))
            .ToListAsync(cancellation);

    private static async Task<IResult> ShowAsync(
        Guid boardId, ClaimsPrincipal user, AppDbContext db, CancellationToken cancellation)
    {
        var userId = user.UserId();

        // The queries below see one state of the board, even while someone changes it.
        await using var transaction =
            await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellation);
        var board = await db.Boards.ReachableBy(userId)
            .AsNoTracking()
            .AsSplitQuery()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .SingleOrDefaultAsync(b => b.Id == boardId, cancellation);
        if (board is null)
        {
            return BoardAccess.BoardNotFound();
        }

        var lists = await db.Lists.AsNoTracking()
            .Where(l => l.BoardId == boardId && l.RemovedAt == null)
            .OrderBy(l => l.Position)
            .ToListAsync(cancellation);
        var cards = await db.Cards.AsNoTracking()
            .AsSplitQuery()
            .Where(c => c.BoardId == boardId && c.ArchivedAt == null)
            .Include(c => c.Checklist.Where(i => i.RemovedAt == null))
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .OrderBy(c => c.Position)
            .ToListAsync(cancellation);

        var members = board.Members
            .Select(m => m.User!)
            .OrderBy(u => u.Id != board.OwnerId)
            .ThenBy(u => u.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(u => new MemberDto(u.Id, u.DisplayName, u.Email!, u.Color, u.Id == board.OwnerId))
            .ToList();
        var cardsByList = cards.ToLookup(c => c.ListId);
        return Results.Ok(new BoardDto(
            board.Id,
            board.Name,
            board.OwnerId == userId,
            members,
            [.. board.Labels.OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase)
                .Select(l => new LabelDto(l.Id, l.Name, l.Color))],
            [.. lists.Select(l => new ListDto(l.Id, l.Name, [.. cardsByList[l.Id].Select(c => ToDto(c, members))]))]));
    }

    private static CardDto ToDto(Card card, IReadOnlyList<MemberDto> members) => new(
        card.Id,
        card.Title,
        card.Description,
        card.Due,
        card.Checklist.Count(i => i.Done),
        card.Checklist.Count,
        [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
        AssigneesOf(card, members),
        card.Placement);

    /// <summary>A removed member stays stored on the card and is not shown.</summary>
    public static List<Guid> AssigneesOf(Card card, IReadOnlyList<MemberDto> members) =>
        [.. members.Select(m => m.Id).Where(id => card.Assignees.Any(a => a.UserId == id))];
}

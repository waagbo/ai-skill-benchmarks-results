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
        boards.MapGet("/{boardId:guid}/revision", RevisionAsync);
        boards.MapPost("/", CreateAsync);
        boards.MapDelete("/{boardId:guid}", DeleteAsync);
    }

    // An open board asks this every few seconds, and loads the board only when the number has risen.
    private static async Task<IResult> RevisionAsync(
        Guid boardId, ClaimsPrincipal user, AppDbContext db, CancellationToken cancellation)
    {
        var revision = await db.Boards.ReachableBy(user.UserId())
            .Where(b => b.Id == boardId)
            .Select(b => (long?)b.Revision)
            .SingleOrDefaultAsync(cancellation);
        return revision is { } found ? Results.Ok(new RevisionDto(found)) : BoardAccess.BoardNotFound();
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

        var comments = await db.Comments
            .Where(c => c.Card!.BoardId == boardId && c.Card.ArchivedAt == null && c.DeletedAt == null)
            .GroupBy(c => c.CardId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Key, group => group.Count, cancellation);

        var members = board.Members
            .OrderBy(m => m.UserId != board.OwnerId)
            .ThenBy(m => m.User!.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(m => new MemberDto(
                m.UserId, m.User!.DisplayName, m.User.Email!, m.User.Color, RoleOf(board, m)))
            .ToList();
        var cardsByList = cards.ToLookup(c => c.ListId);
        return Results.Ok(new BoardDto(
            board.Id,
            board.Name,
            members.Single(m => m.Id == userId).Role,
            members,
            [.. board.Labels.OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase)
                .Select(l => new LabelDto(l.Id, l.Name, l.Color))],
            [.. lists.Select(l => new ListDto(l.Id, l.Name,
                [.. cardsByList[l.Id].Select(c => ToDto(c, members, comments.GetValueOrDefault(c.Id)))]))])
        {
            Revision = board.Revision,
        });
    }

    private static BoardRole RoleOf(Board board, BoardMember member) =>
        member.UserId == board.OwnerId ? BoardRole.Owner
        : member.IsViewer ? BoardRole.Viewer
        : BoardRole.Editor;

    private static CardDto ToDto(Card card, IReadOnlyList<MemberDto> members, int comments) => new(
        card.Id,
        card.Title,
        card.Description,
        card.Due,
        card.Checklist.Count(i => i.Done),
        card.Checklist.Count,
        [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
        AssigneesOf(card, members),
        card.Placement)
    {
        CommentCount = comments,
    };

    /// <summary>A removed member stays stored on the card and is not shown.</summary>
    public static List<Guid> AssigneesOf(Card card, IReadOnlyList<MemberDto> members) =>
        [.. members.Select(m => m.Id).Where(id => card.Assignees.Any(a => a.UserId == id))];
}

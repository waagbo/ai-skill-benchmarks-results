using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;
using TaskBoard.Shared;

namespace TaskBoard.Api.Endpoints;

/// <summary>The board the request is about, and the signed-in user's place on it.</summary>
public class BoardAccess
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public bool IsOwner { get; set; }
}

public static class Common
{
    public static Guid UserId(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static IResult Invalid(string message) => Results.Problem(message, statusCode: StatusCodes.Status400BadRequest);

    /// <summary>Trims a required, single-line text. Returns null when it is empty or too long.</summary>
    public static string? Clean(string? value, int max)
    {
        value = value?.Trim();
        return string.IsNullOrEmpty(value) || value.Length > max ? null : value;
    }

    /// <summary>
    /// Every route below /boards/{boardId} goes through here. Non-members get 404, so that board ids
    /// reveal nothing. Changes lock the board row, which serialises them per board and keeps positions consistent.
    /// </summary>
    public static async ValueTask<object?> RequireMember(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var db = http.RequestServices.GetRequiredService<BoardDbContext>();
        var access = http.RequestServices.GetRequiredService<BoardAccess>();
        access.BoardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
        access.UserId = http.User.UserId();

        var reading = HttpMethods.IsGet(http.Request.Method);
        await using var transaction = await db.Database.BeginTransactionAsync(
            reading ? IsolationLevel.RepeatableRead : IsolationLevel.ReadCommitted);
        if (!reading)
            await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {access.BoardId} FOR UPDATE""");

        var role = await db.BoardMembers
            .Where(m => m.BoardId == access.BoardId && m.UserId == access.UserId
                && db.Boards.Any(b => b.Id == m.BoardId && b.ArchivedAt == null))
            .Select(m => (BoardRole?)m.Role)
            .SingleOrDefaultAsync();
        if (role is null) return Results.NotFound();
        access.IsOwner = role == BoardRole.Owner;

        var result = await next(context);
        if (result is not IStatusCodeHttpResult { StatusCode: >= 400 }) await transaction.CommitAsync();
        return result;
    }

    /// <summary>The whole board as the client shows it. Changes answer with this, so the client is never guessing.</summary>
    public static async Task<BoardDto> LoadBoardAsync(this BoardDbContext db, BoardAccess access)
    {
        db.ChangeTracker.Clear();
        var board = await db.Boards.AsNoTracking().AsSplitQuery()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null)).ThenInclude(c => c.Checklist)
            .Include(b => b.Lists).ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null)).ThenInclude(c => c.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null)).ThenInclude(c => c.Assignees)
            .SingleAsync(b => b.Id == access.BoardId);

        return new BoardDto(board.Id, board.Name, access.IsOwner,
            Members(board.Members),
            [.. board.Labels.OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase).Select(l => new LabelDto(l.Id, l.Name, l.Colour))],
            [.. board.Lists.OrderBy(l => l.Position).Select(l => new ListDto(l.Id, l.Name,
                [.. l.Cards.OrderBy(c => c.Position).Select(c => new CardDto(
                    c.Id, c.Title, c.Description, c.DueDate, c.Version,
                    [.. c.Labels.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Select(x => x.Id)],
                    [.. c.Assignees.OrderBy(x => x.DisplayName).Select(x => x.Id)],
                    [.. c.Checklist.Where(i => i.ArchivedAt == null).OrderBy(i => i.Position)
                        .Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))]))]))]);
    }

    public static List<MemberDto> Members(IEnumerable<BoardMember> members) =>
        [.. members.OrderBy(m => m.Role).ThenBy(m => m.User.DisplayName)
            .Select(m => new MemberDto(m.UserId, m.User.DisplayName, m.User.Email!, m.Role == BoardRole.Owner))];
}

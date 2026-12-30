using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;
using static TaskBoard.Web.Api.ApiSetup;

namespace TaskBoard.Web.Api;

public static class BoardEndpoints
{
    public static void MapBoards(this IEndpointRouteBuilder api)
    {
        var boards = api.MapGroup("/boards");

        boards.MapGet("/", async (ClaimsPrincipal user, BoardDbContext db) =>
        {
            var userId = user.Id();
            var found = await db.Boards.AsNoTracking()
                .Where(b => b.DeletedAt == null && b.Members.Any(m => m.UserId == userId))
                .OrderBy(b => b.CreatedAt)
                .Include(b => b.Members).ThenInclude(m => m.User)
                .ToListAsync();
            return found.Select(b => new BoardSummaryDto(b.Id, b.Name, b.OwnerId == userId, ToUsers(b.Members)));
        });

        boards.MapPost("/", async (NameRequest request, ClaimsPrincipal user, BoardDbContext db) =>
        {
            if (!TryClean(request.Name, Limits.Name, out var name))
                return Invalid($"Enter a board name of at most {Limits.Name} characters.");
            var board = new Board
            {
                Name = name,
                OwnerId = user.Id(),
                Members = [new() { UserId = user.Id() }],
                Labels = DefaultLabels.Create(),
            };
            db.Boards.Add(board);
            await db.SaveChangesAsync();
            return Results.Ok(new BoardSummaryDto(board.Id, board.Name, true, []));
        });

        boards.MapGet("/{boardId:guid}", async (Guid boardId, ClaimsPrincipal user, BoardDbContext db) =>
        {
            var userId = user.Id();
            var board = await db.Boards.AsNoTracking().AsSplitQuery()
                .Where(b => b.Id == boardId && b.DeletedAt == null && b.Members.Any(m => m.UserId == userId))
                .Include(b => b.Members).ThenInclude(m => m.User)
                .Include(b => b.Labels)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Labels)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Checklist)
                .SingleOrDefaultAsync();
            return board is null ? Results.NotFound() : Results.Ok(ToDto(board));
        });

        boards.MapDelete("/{boardId:guid}", (Guid boardId, ClaimsPrincipal user, BoardDbContext db) =>
            db.ChangeBoardAsync(boardId, user.Id(), board =>
            {
                if (board.OwnerId != user.Id())
                    return Task.FromResult(Results.StatusCode(StatusCodes.Status403Forbidden));
                board.DeletedAt = DateTime.UtcNow;
                return Task.FromResult(Results.NoContent());
            }));

        boards.MapGet("/deleted", async (ClaimsPrincipal user, BoardDbContext db) =>
        {
            var userId = user.Id();
            return await db.Boards.AsNoTracking()
                .Where(b => b.OwnerId == userId && b.DeletedAt != null)
                .OrderByDescending(b => b.DeletedAt)
                .Select(b => new DeletedBoardDto(b.Id, b.Name, b.DeletedAt!.Value))
                .ToListAsync();
        });

        // Only the owner can see a deleted board at all, so everyone else gets 404.
        boards.MapPost("/{boardId:guid}/restore", async (Guid boardId, ClaimsPrincipal user, BoardDbContext db) =>
        {
            var userId = user.Id();
            var restored = await db.Boards
                .Where(b => b.Id == boardId && b.OwnerId == userId && b.DeletedAt != null)
                .ExecuteUpdateAsync(b => b.SetProperty(x => x.DeletedAt, (DateTime?)null));
            return restored == 1 ? Results.NoContent() : Results.NotFound();
        });

        boards.MapPost("/{boardId:guid}/members", (Guid boardId, AddMemberRequest request, ClaimsPrincipal user, BoardDbContext db) =>
            db.ChangeBoardAsync(boardId, user.Id(), async board =>
            {
                if (board.OwnerId != user.Id())
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                var email = (request.Email ?? "").Trim().ToUpperInvariant();
                var added = await db.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == email);
                if (added is null)
                    return Invalid("There is no user with that email address.");
                if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == added.Id))
                    return Invalid($"{added.Name} is already a member.");
                db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = added.Id });
                return Results.NoContent();
            }));

        boards.MapDelete("/{boardId:guid}/members/{memberId}", (Guid boardId, string memberId, ClaimsPrincipal user, BoardDbContext db) =>
            db.ChangeBoardAsync(boardId, user.Id(), async board =>
            {
                if (board.OwnerId != user.Id())
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                if (memberId == board.OwnerId)
                    return Invalid("The owner cannot be removed.");
                var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == memberId);
                if (member is null)
                    return Results.NotFound();
                // Their card assignments are kept but not shown, and come back if they are added again.
                db.BoardMembers.Remove(member);
                return Results.NoContent();
            }));

        boards.MapPost("/{boardId:guid}/lists", (Guid boardId, NameRequest request, ClaimsPrincipal user, BoardDbContext db) =>
            db.ChangeBoardAsync(boardId, user.Id(), async _ =>
            {
                if (!TryClean(request.Name, Limits.Name, out var name))
                    return Invalid($"Enter a list name of at most {Limits.Name} characters.");
                var count = await db.Lists.CountAsync(l => l.BoardId == boardId);
                db.Lists.Add(new BoardList { BoardId = boardId, Name = name, Position = count });
                return Results.NoContent();
            }));

        boards.MapPut("/{boardId:guid}/lists/{listId:guid}", (Guid boardId, Guid listId, NameRequest request, ClaimsPrincipal user, BoardDbContext db) =>
            db.ChangeBoardAsync(boardId, user.Id(), async _ =>
            {
                if (!TryClean(request.Name, Limits.Name, out var name))
                    return Invalid($"Enter a list name of at most {Limits.Name} characters.");
                var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == boardId);
                if (list is null)
                    return Results.NotFound();
                list.Name = name;
                return Results.NoContent();
            }));

        boards.MapPost("/{boardId:guid}/lists/{listId:guid}/move", (Guid boardId, Guid listId, MoveListRequest request, ClaimsPrincipal user, BoardDbContext db) =>
            db.ChangeBoardAsync(boardId, user.Id(), async _ =>
            {
                var lists = await db.Lists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ToListAsync();
                var list = lists.SingleOrDefault(l => l.Id == listId);
                if (list is null)
                    return Results.NotFound();
                lists.Remove(list);
                lists.Insert(Math.Clamp(request.Position, 0, lists.Count), list);
                for (var i = 0; i < lists.Count; i++)
                    lists[i].Position = i;
                return Results.NoContent();
            }));
    }

    private static List<UserDto> ToUsers(IEnumerable<BoardMember> members) =>
        [.. members.Select(m => new UserDto(m.UserId, m.User.Email!, m.User.Name)).OrderBy(u => u.Name)];

    private static BoardDto ToDto(Board board) => new(
        board.Id,
        board.Name,
        board.OwnerId,
        ToUsers(board.Members),
        [.. board.Labels.OrderBy(l => l.Name).Select(l => new LabelDto(l.Id, l.Name, l.Color))],
        [.. board.Lists.OrderBy(l => l.Position).Select(l => new ListDto(l.Id, l.Name,
            [.. l.Cards.OrderBy(c => c.Position).Select(c => new CardDto(
                c.Id, c.Title, c.Description, c.DueDate,
                [.. c.Labels.OrderBy(x => x.Name).Select(x => x.Id)],
                [.. c.Assignees.Select(a => a.UserId).Where(id => board.Members.Any(m => m.UserId == id)).Order()],
                [.. c.Checklist.Where(i => i.ArchivedAt == null).OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))],
                c.Version))]))]);
}

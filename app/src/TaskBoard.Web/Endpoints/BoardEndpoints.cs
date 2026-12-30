using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class BoardEndpoints
{
    /// <summary>The overview: listing and creating boards.</summary>
    public static void MapBoards(this RouteGroupBuilder api)
    {
        api.MapGet("/boards", async (ClaimsPrincipal user, AppDbContext db, CancellationToken ct) =>
        {
            var userId = user.UserId();
            var boards = await db.Boards
                .Where(b => b.Members.Any(m => m.UserId == userId))
                .OrderBy(b => b.CreatedAt)
                .Select(b => new
                {
                    b.Id,
                    b.Name,
                    CardCount = b.Lists.SelectMany(l => l.Cards).Count(),
                    Members = b.Members
                        .Select(m => new MemberDto(m.UserId, m.User!.DisplayName, m.User.Email!, m.Role))
                        .ToList(),
                })
                .ToListAsync(ct);

            return boards.Select(b => new BoardSummaryDto(b.Id, b.Name, b.CardCount, Sorted(b.Members)));
        });

        api.MapPost("/boards", async (
            CreateBoardRequest request, ClaimsPrincipal user, AppDbContext db, CancellationToken ct) =>
        {
            if (!Api.TryText(request.Name, Limits.BoardName, out var name))
            {
                return Api.TextRequired("A board name", Limits.BoardName);
            }

            var board = new Board { Name = name };
            board.Members.Add(new BoardMember { UserId = user.UserId(), Role = BoardRole.Owner });
            board.Labels.AddRange(DefaultLabels.Create());
            db.Boards.Add(board);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/boards/{board.Id}", new CreatedDto(board.Id));
        });
    }

    /// <summary>A single board and its members. Membership has already been checked.</summary>
    public static void MapBoard(this RouteGroupBuilder group)
    {
        group.MapGet("", GetBoard);

        group.MapDelete("", async (Guid boardId, AppDbContext db, CancellationToken ct) =>
        {
            await db.Boards.Where(b => b.Id == boardId).ExecuteDeleteAsync(ct);
            return Results.NoContent();
        }).AddEndpointFilter(Api.RequireOwner);

        group.MapPost("/members", async (
            Guid boardId, AddMemberRequest request, AppDbContext db, UserManager<AppUser> users,
            CancellationToken ct) =>
        {
            if (!Api.TryText(request.Email, Limits.Email, out var email))
            {
                return Api.Invalid("Enter the email address of the person to add.");
            }

            var user = await users.FindByEmailAsync(email);
            if (user is null)
            {
                return Api.Invalid("There is no user with that email address.");
            }

            await using var transaction = await db.LockBoardAsync(boardId, ct);
            if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id, ct))
            {
                return Api.Conflict($"{user.DisplayName} is already a member of this board.");
            }

            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = user.Id, Role = BoardRole.Member });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Results.NoContent();
        }).AddEndpointFilter(Api.RequireOwner);

        group.MapDelete("/members/{userId:guid}", async (
            Guid boardId, Guid userId, AppDbContext db, CancellationToken ct) =>
        {
            await using var transaction = await db.LockBoardAsync(boardId, ct);
            var member = await db.BoardMembers.SingleOrDefaultAsync(
                m => m.BoardId == boardId && m.UserId == userId, ct);
            if (member is null)
            {
                return Results.NotFound();
            }

            if (member.Role == BoardRole.Owner)
            {
                return Api.Invalid("The owner cannot be removed from the board.");
            }

            // Someone who left the board cannot stay assigned to its cards.
            await db.Set<CardAssignee>()
                .Where(a => a.UserId == userId
                    && db.Cards.Any(c => c.Id == a.CardId && c.List!.BoardId == boardId))
                .ExecuteDeleteAsync(ct);

            db.BoardMembers.Remove(member);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Results.NoContent();
        }).AddEndpointFilter(Api.RequireOwner);
    }

    private static async Task<IResult> GetBoard(Guid boardId, HttpContext http, AppDbContext db, CancellationToken ct)
    {
        var board = await db.Boards
            .AsNoTracking()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Checklist)
            .AsSplitQuery()
            .SingleOrDefaultAsync(b => b.Id == boardId, ct);

        if (board is null)
        {
            return Results.NotFound();
        }

        var members = Sorted(board.Members.Select(
            m => new MemberDto(m.UserId, m.User!.DisplayName, m.User.Email!, m.Role)));
        var labels = board.Labels
            .OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase)
            .Select(l => new LabelDto(l.Id, l.Name, l.Color))
            .ToList();
        var memberOrder = members.Select((m, index) => (m.Id, index)).ToDictionary(x => x.Id, x => x.index);

        var lists = board.Lists
            .OrderBy(l => l.Position)
            .Select(l => new ListDto(l.Id, l.Name, l.Cards
                .OrderBy(c => c.Position)
                .Select(c => new CardSummaryDto(
                    c.Id,
                    c.Title,
                    c.Description,
                    c.DueDate,
                    c.Labels.OrderBy(x => x.Position).Select(x => x.LabelId).ToList(),
                    c.Assignees.Select(a => a.UserId).OrderBy(id => memberOrder.GetValueOrDefault(id)).ToList(),
                    c.Checklist.Count(i => i.Done),
                    c.Checklist.Count))
                .ToList()))
            .ToList();

        return Results.Ok(new BoardDto(board.Id, board.Name, http.BoardRole(), members, labels, lists));
    }

    /// <summary>Owner first, then by name.</summary>
    private static List<MemberDto> Sorted(IEnumerable<MemberDto> members) =>
        members
            .OrderByDescending(m => m.Role == BoardRole.Owner)
            .ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
}

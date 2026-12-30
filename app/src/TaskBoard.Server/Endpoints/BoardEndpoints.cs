using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Endpoints;

public static class BoardEndpoints
{
    public static void MapBoards(this RouteGroupBuilder api)
    {
        api.MapGet("/boards", GetBoardsAsync);
        api.MapPost("/boards", CreateBoardAsync);

        var board = api.MapGroup("/boards/{boardId:guid}");
        board.AddEndpointFilter(BoardAccess.RequireMembership);

        board.MapGet("", async (Guid boardId, AppDbContext db, CancellationToken ct) =>
            TypedResults.Ok(await db.ReadBoardAsync(boardId, ct)));
        board.MapPost("/labels", CreateLabelAsync);
        board.MapPost("/members", AddMemberAsync);
        board.MapDelete("/members/{userId:guid}", RemoveMemberAsync);

        board.MapLists();
        board.MapCards();
    }

    private static async Task<IResult> GetBoardsAsync(ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var userId = principal.GetUserId();
        var boards = await db.Boards
            .AsNoTracking()
            .Where(b => b.Members.Any(m => m.UserId == userId))
            .Include(b => b.Members).ThenInclude(m => m.User)
            .OrderBy(b => b.CreatedAt)
            .ToListAsync(ct);

        return TypedResults.Ok(boards
            .Select(b => new BoardSummaryDto(b.Id, b.Name, [.. b.Members.ToDtos().Select(m => m.User)]))
            .ToList());
    }

    private static async Task<IResult> CreateBoardAsync(
        CreateBoardRequest request, ClaimsPrincipal principal, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        if (!Validation.Required(request.Name, Limits.BoardName, "Name", out var name, out var error))
        {
            return error;
        }

        var boardId = Guid.CreateVersion7();
        var now = time.GetUtcNow();
        db.Boards.Add(new Board
        {
            Id = boardId,
            Name = name,
            CreatedAt = now,
            Members = [new BoardMember { UserId = principal.GetUserId(), IsOwner = true, AddedAt = now }],
            Labels = DefaultLabels.For(boardId),
        });
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/api/boards/{boardId}", await db.ReadBoardAsync(boardId, ct));
    }

    private static async Task<IResult> CreateLabelAsync(
        Guid boardId, CreateLabelRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!Validation.Required(request.Name, Limits.LabelName, "Name", out var name, out var error))
        {
            return error;
        }

        if (!LabelColors.All.Contains(request.Color))
        {
            return Validation.Problem("Color", "Unknown label colour.");
        }

        var names = await db.Labels.Where(l => l.BoardId == boardId).Select(l => l.Name).ToListAsync(ct);
        if (names.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return Validation.Problem("Name", $"This board already has a label called {name}.");
        }

        db.Labels.Add(new Label { Id = Guid.CreateVersion7(), BoardId = boardId, Name = name, Color = request.Color });

        return await db.CommitAndReturnBoardAsync(boardId, ct);
    }

    private static async Task<IResult> AddMemberAsync(
        Guid boardId,
        AddMemberRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        UserManager<AppUser> users,
        TimeProvider time,
        CancellationToken ct)
    {
        if (!await IsOwnerAsync(db, boardId, principal, ct))
        {
            return OwnerOnly();
        }

        var user = string.IsNullOrWhiteSpace(request.Email) ? null : await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return Validation.Problem("Email", "There is no user with that email address.");
        }

        if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id, ct))
        {
            return Validation.Problem("Email", $"{user.DisplayName} is already a member.");
        }

        db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = user.Id, AddedAt = time.GetUtcNow() });

        return await db.CommitAndReturnBoardAsync(boardId, ct);
    }

    private static async Task<IResult> RemoveMemberAsync(
        Guid boardId, Guid userId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        if (!await IsOwnerAsync(db, boardId, principal, ct))
        {
            return OwnerOnly();
        }

        var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, ct);
        if (member is null)
        {
            return TypedResults.NotFound();
        }

        if (member.IsOwner)
        {
            return Validation.Problem("Member", "The owner cannot be removed from the board.");
        }

        db.BoardMembers.Remove(member);

        // Someone who is no longer a member cannot stay assigned to the board's cards.
        var cards = await db.Cards
            .Where(c => c.List.BoardId == boardId && c.Assignees.Any(a => a.UserId == userId))
            .Include(c => c.Assignees)
            .ToListAsync(ct);
        foreach (var card in cards)
        {
            card.Assignees.RemoveAll(a => a.UserId == userId);
            card.Version++;
        }

        return await db.CommitAndReturnBoardAsync(boardId, ct);
    }

    private static Task<bool> IsOwnerAsync(
        AppDbContext db, Guid boardId, ClaimsPrincipal principal, CancellationToken ct)
    {
        var userId = principal.GetUserId();
        return db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == userId && m.IsOwner, ct);
    }

    private static IResult OwnerOnly() =>
        TypedResults.Problem("Only the owner of the board can change its members.", statusCode: 403);
}

using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;
using TaskBoard.Shared;
using static TaskBoard.Api.Endpoints.Common;

namespace TaskBoard.Api.Endpoints;

public static class BoardEndpoints
{
    public static void MapBoardEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/boards", async (ClaimsPrincipal user, BoardDbContext db) =>
        {
            var userId = user.UserId();
            var boards = await db.Boards.AsNoTracking()
                .Where(b => b.ArchivedAt == null && b.Members.Any(m => m.UserId == userId))
                .Include(b => b.Members).ThenInclude(m => m.User)
                .OrderBy(b => b.CreatedAt)
                .ToListAsync();
            return boards.Select(b => new BoardSummaryDto(b.Id, b.Name,
                b.Members.Any(m => m.UserId == userId && m.Role == BoardRole.Owner), Members(b.Members)));
        });

        api.MapPost("/boards", async (NameRequest request, ClaimsPrincipal user, BoardDbContext db) =>
        {
            if (Clean(request.Name, Limits.Name) is not { } name) return Invalid($"Enter a name of at most {Limits.Name} characters.");
            var board = new Board { Name = name, CreatedAt = DateTimeOffset.UtcNow };
            board.Members.Add(new() { UserId = user.UserId(), Role = BoardRole.Owner });
            board.Labels.AddRange(DefaultLabels.Create());
            db.Boards.Add(board);
            await db.SaveChangesAsync();
            return Results.Ok(await db.LoadBoardAsync(new BoardAccess { BoardId = board.Id, UserId = user.UserId(), IsOwner = true }));
        });

        var boards = api.MapGroup("/boards/{boardId:guid}").AddEndpointFilter(RequireMember);

        boards.MapGet("/", async (BoardAccess access, BoardDbContext db) => Results.Ok(await db.LoadBoardAsync(access)));

        boards.MapDelete("/", async (BoardAccess access, BoardDbContext db) =>
        {
            if (!access.IsOwner) return Results.Forbid();
            var board = await db.Boards.SingleAsync(b => b.Id == access.BoardId);
            board.ArchivedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        boards.MapPost("/members", async (AddMemberRequest request, BoardAccess access, BoardDbContext db, UserManager<User> users) =>
        {
            if (!access.IsOwner) return Results.Forbid();
            var user = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
            if (user is null) return Invalid("There is no user with that email address.");
            if (await db.BoardMembers.AnyAsync(m => m.BoardId == access.BoardId && m.UserId == user.Id))
                return Invalid($"{user.DisplayName} is already a member.");
            db.BoardMembers.Add(new() { BoardId = access.BoardId, UserId = user.Id, Role = BoardRole.Member });
            await db.SaveChangesAsync();
            return Results.Ok(await db.LoadBoardAsync(access));
        });

        boards.MapDelete("/members/{userId:guid}", async (Guid userId, BoardAccess access, BoardDbContext db) =>
        {
            if (!access.IsOwner) return Results.Forbid();
            var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == access.BoardId && m.UserId == userId);
            if (member is null) return Results.NotFound();
            if (member.Role == BoardRole.Owner) return Invalid("The owner cannot be removed.");

            var assigned = await db.Cards
                .Where(c => c.List.BoardId == access.BoardId && c.Assignees.Any(a => a.Id == userId))
                .Include(c => c.Assignees).ToListAsync();
            foreach (var card in assigned) card.Assignees.RemoveAll(a => a.Id == userId);
            db.BoardMembers.Remove(member);
            await db.SaveChangesAsync();
            return Results.Ok(await db.LoadBoardAsync(access));
        });

        boards.MapPost("/labels", (LabelRequest request, BoardAccess access, BoardDbContext db) =>
            SaveLabel(null, request, access, db));
        boards.MapPut("/labels/{labelId:guid}", (Guid labelId, LabelRequest request, BoardAccess access, BoardDbContext db) =>
            SaveLabel(labelId, request, access, db));
    }

    /// <summary>Names are unique on a board, so that labels can always be told apart without colour.</summary>
    private static async Task<IResult> SaveLabel(Guid? labelId, LabelRequest request, BoardAccess access, BoardDbContext db)
    {
        if (Clean(request.Name, Limits.LabelName) is not { } name) return Invalid($"Enter a name of at most {Limits.LabelName} characters.");
        if (!Enum.IsDefined(request.Colour)) return Invalid("Unknown colour.");

        var labels = await db.Labels.Where(l => l.BoardId == access.BoardId).ToListAsync();
        if (labels.Any(l => l.Id != labelId && string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)))
            return Invalid("This board already has a label with that name.");

        if (labelId is null)
            db.Labels.Add(new() { BoardId = access.BoardId, Name = name, Colour = request.Colour });
        else if (labels.SingleOrDefault(l => l.Id == labelId) is { } label)
            (label.Name, label.Colour) = (name, request.Colour);
        else
            return Results.NotFound();

        await db.SaveChangesAsync();
        return Results.Ok(await db.LoadBoardAsync(access));
    }
}

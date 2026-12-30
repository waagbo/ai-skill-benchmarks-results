using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Features.Labels;
using TaskBoard.Web.Features.Lists;
using TaskBoard.Web.Features.Members;

namespace TaskBoard.Web.Features.Boards;

public static class BoardEndpoints
{
    public static void MapBoards(this RouteGroupBuilder api)
    {
        api.MapGet("/boards", ListAsync);
        api.MapPost("/boards", CreateAsync);

        var board = api.MapGroup("/boards/{boardId:guid}").AddEndpointFilter<BoardAccess>();
        board.MapGet("", GetAsync);
        board.MapDelete("", RemoveAsync).AddEndpointFilter<OwnerOnly>();
        board.MapLists();
        board.MapCards();
        board.MapMembers();
        board.MapArchive();
        board.MapLabels();
    }

    private static async Task<IResult> ListAsync(ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var userId = principal.Id();
        var boards = await db.Boards
            .Where(b => b.RemovedAt == null && b.Members.Any(m => m.UserId == userId))
            .OrderBy(b => b.CreatedAt)
            .Select(b => new BoardSummaryDto(b.Id, b.Name))
            .ToListAsync(ct);
        return Results.Ok(boards);
    }

    private static async Task<IResult> CreateAsync(
        NameRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        if (!Text.TryClean(request.Name, Text.NameLength, out var name))
            return Refuse.Invalid("Enter a name of 1 to 100 characters.");

        var board = new Board
        {
            Id = Guid.CreateVersion7(),
            Name = name,
            OwnerId = principal.Id(),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        board.Members.Add(new() { UserId = board.OwnerId });
        db.Boards.Add(board);
        await db.SaveChangesAsync(ct);

        return Results.Ok(new BoardSummaryDto(board.Id, board.Name));
    }

    private static async Task<IResult> RemoveAsync(Guid boardId, AppDbContext db, CancellationToken ct)
    {
        var board = await db.Boards.SingleAsync(b => b.Id == boardId, ct);
        board.RemovedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> GetAsync(
        Guid boardId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var board = await db.Boards.AsNoTracking()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists.Where(l => l.RemovedAt == null))
            .ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null))
            .AsSplitQuery()
            .SingleAsync(b => b.Id == boardId, ct);

        var cardIds = board.Lists.SelectMany(l => l.Cards).Select(c => c.Id).ToList();
        var cards = await db.Cards.AsNoTracking()
            .Where(c => cardIds.Contains(c.Id))
            .WithDetails()
            .ToDictionaryAsync(c => c.Id, ct);

        return Results.Ok(new BoardDto(
            board.Id,
            board.Name,
            board.OwnerId == principal.Id(),
            [.. board.Members
                .Select(m => new MemberDto(m.UserId, m.User.DisplayName, m.User.Email!, m.UserId == board.OwnerId))
                .OrderByDescending(m => m.IsOwner).ThenBy(m => m.Name)],
            [.. board.Labels.OrderBy(l => l.Position).Select(l => new LabelDto(l.Id, l.Name, l.Color))],
            [.. board.Lists.OrderBy(l => l.Position).Select(l => new ListDto(
                l.Id, l.Name, [.. l.Cards.OrderBy(c => c.Position).Select(c => cards[c.Id].ToDto())]))]));
    }
}

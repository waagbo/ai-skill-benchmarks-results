using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class BoardEndpoints
{
    public static void MapBoards(this IEndpointRouteBuilder api)
    {
        var boards = api.MapGroup("/boards");

        boards.MapGet("/", async (AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation) =>
        {
            var userId = user.Id();
            var mine = await db.Boards
                .AsNoTracking()
                .Where(b => b.Members.Any(m => m.UserId == userId))
                .Include(b => b.Members).ThenInclude(m => m.User)
                .OrderBy(b => b.CreatedAt)
                .AsSplitQuery()
                .ToListAsync(cancellation);

            return mine.Select(b => new BoardSummaryDto(b.Id, b.Name, ToMembers(b.Members))).ToList();
        });

        boards.MapPost("/", async (CreateBoardRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation) =>
        {
            if (!Validation.TryClean(request.Name, Limits.BoardName, out var name))
            {
                return Validation.Invalid("name", $"Enter a name of at most {Limits.BoardName} characters.");
            }

            var board = new Board { Name = name };
            board.Members.Add(new BoardMember { UserId = user.Id(), Role = BoardRole.Owner });
            board.Labels.AddRange(DefaultLabels.All.Select(l => new Label { Name = l.Name, Color = l.Color }));
            db.Boards.Add(board);
            await db.SaveChangesAsync(cancellation);

            return Results.Created($"/api/boards/{board.Id}", new { board.Id });
        });

        boards.MapGet("/{boardId:guid}", async (Guid boardId, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation) =>
        {
            if (await db.FindRoleAsync(boardId, user, cancellation) is not { } role)
            {
                return Results.NotFound();
            }

            var board = await db.Boards
                .AsNoTracking()
                .Include(b => b.Members).ThenInclude(m => m.User)
                .Include(b => b.Labels)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Labels)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
                .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Checklist)
                .AsSplitQuery()
                .SingleAsync(b => b.Id == boardId, cancellation);

            var members = ToMembers(board.Members);
            var memberOrder = members.Select((m, index) => (m.UserId, index)).ToDictionary(m => m.UserId, m => m.index);

            return Results.Ok(new BoardDto(
                board.Id,
                board.Name,
                role == BoardRole.Owner,
                members,
                board.Labels.OrderBy(l => l.Name).Select(l => new LabelDto(l.Id, l.Name, l.Color)).ToList(),
                board.Lists
                    .OrderBy(l => l.Position).ThenBy(l => l.Id)
                    .Select(l => new ListDto(l.Id, l.Name, l.Cards
                        .OrderBy(c => c.Position).ThenBy(c => c.Id)
                        .Select(c => new CardSummaryDto(
                            c.Id,
                            c.Title,
                            c.Description,
                            c.DueDate,
                            c.Labels.OrderBy(x => x.Position).Select(x => x.LabelId).ToList(),
                            c.Assignees.Select(a => a.UserId).OrderBy(id => memberOrder.GetValueOrDefault(id)).ToList(),
                            c.Checklist.Count(i => i.IsDone),
                            c.Checklist.Count))
                        .ToList()))
                    .ToList()));
        });
    }

    /// <summary>Owners first, then by name.</summary>
    private static List<MemberDto> ToMembers(IEnumerable<BoardMember> members) =>
        members
            .OrderByDescending(m => m.Role)
            .ThenBy(m => m.User.DisplayName)
            .Select(m => new MemberDto(m.UserId, m.User.DisplayName, m.User.Email!, m.Role == BoardRole.Owner))
            .ToList();
}

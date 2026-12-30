using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

internal static class GetBoard
{
    public static async Task<Results<Ok<BoardDetail>, NotFound>> HandleAsync(
        Guid boardId, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        var userId = user.UserId();
        // The parts are read one after another: from one snapshot, so that they fit together.
        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var board = await db.Boards
            .VisibleTo(userId)
            .Where(b => b.Id == boardId)
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists.Where(l => l.RemovedAt == null)).ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null)).ThenInclude(c => c.Labels)
            .Include(b => b.Lists.Where(l => l.RemovedAt == null)).ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null)).ThenInclude(c => c.Assignees)
            .Include(b => b.Lists.Where(l => l.RemovedAt == null)).ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null)).ThenInclude(c => c.Checklist)
            .AsSplitQuery()
            .AsNoTracking()
            .SingleOrDefaultAsync(ct);
        if (board?.Members.SingleOrDefault(m => m.UserId == userId) is not { } me)
        {
            return TypedResults.NotFound();
        }

        var comments = await db.Comments
            .Where(c => c.DeletedAt == null && db.Cards.Any(card => card.Id == c.CardId && card.BoardId == boardId && card.ArchivedAt == null))
            .GroupBy(c => c.CardId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, ct);

        return TypedResults.Ok(new BoardDetail(
            board.Id,
            board.Name,
            me.Role,
            [.. board.Members.OrderBy(m => m.Role).ThenBy(m => m.User.DisplayName)
                .Select(m => new MemberDto(m.UserId, m.User.DisplayName, m.User.Email!, m.Role))],
            [.. board.Labels.OrderBy(l => l.NormalizedName).Select(l => new LabelDto(l.Id, l.Name, l.Color))],
            [.. board.Lists.OrderBy(l => l.Position).Select(l => new ListDto(
                l.Id,
                l.Name,
                [.. l.Cards.OrderBy(c => c.Position).Select(c => Summary(c, comments.GetValueOrDefault(c.Id)))]))],
            board.Revision));
    }

    private static CardSummary Summary(Card card, int comments) => new(
        card.Id,
        card.Title,
        card.Description,
        card.DueDate,
        card.Version,
        [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
        [.. card.Assignees.OrderBy(a => a.Position).Select(a => a.UserId)],
        card.Checklist.Count(i => i.Done),
        card.Checklist.Count,
        comments);
}

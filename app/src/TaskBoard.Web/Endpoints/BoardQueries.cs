using System.Data;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class BoardQueries
{
    public static async Task<IReadOnlyList<BoardSummaryDto>> ListAsync(AppDbContext db, Guid userId)
    {
        var boards = await db.Boards
            .AsNoTracking()
            .Where(b => b.DeletedAt == null && b.Members.Any(m => m.UserId == userId))
            .Include(b => b.Members).ThenInclude(m => m.User)
            .OrderBy(b => b.CreatedAt).ThenBy(b => b.Id)
            .AsSplitQuery()
            .ToListAsync();

        return [.. boards.Select(b => new BoardSummaryDto(
            b.Id,
            b.Name,
            [.. Ordered(b.Members).Select(m => AuthEndpoints.ToDto(m.User!))]))];
    }

    /// <returns>Null when the board does not exist, has been deleted or the user is not a member of it.</returns>
    public static async Task<BoardDto?> LoadAsync(AppDbContext db, Guid boardId, Guid userId)
    {
        // The board is read with several queries. One snapshot keeps them consistent with each other
        // while others are writing.
        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);

        var board = await db.Boards
            .AsNoTracking()
            .Where(b => b.Id == boardId && b.DeletedAt == null && b.Members.Any(m => m.UserId == userId))
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null)).ThenInclude(c => c.Checklist)
            .Include(b => b.Lists).ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null)).ThenInclude(c => c.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null)).ThenInclude(c => c.Assignees)
            .AsSplitQuery()
            .SingleOrDefaultAsync();

        if (board is null)
        {
            return null;
        }

        return new BoardDto(
            board.Id,
            board.Name,
            board.Members.Any(m => m.UserId == userId && m.Role == BoardRole.Owner),
            [.. Ordered(board.Members).Select(m => new MemberDto(m.UserId, m.User!.Email!, m.User.DisplayName, m.Role))],
            [.. board.Labels.OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase).Select(l => new LabelDto(l.Id, l.Name, l.Color))],
            [.. board.Lists.OrderBy(l => l.Position).ThenBy(l => l.Id).Select(l => new ListDto(
                l.Id,
                l.Name,
                [.. l.Cards.OrderBy(c => c.Position).ThenBy(c => c.Id).Select(ToDto)]))]);
    }

    /// <returns>The newest first, or null when the user may not see the board.</returns>
    public static async Task<IReadOnlyList<ArchivedCardDto>?> ArchivedCardsAsync(AppDbContext db, Guid boardId, Guid userId)
    {
        if (!await db.Boards.AnyAsync(b => b.Id == boardId && b.DeletedAt == null && b.Members.Any(m => m.UserId == userId)))
        {
            return null;
        }

        var cards = await db.Cards
            .AsNoTracking()
            .Where(c => c.List!.BoardId == boardId && c.ArchivedAt != null)
            .Include(c => c.List)
            .Include(c => c.Labels)
            .OrderByDescending(c => c.ArchivedAt).ThenBy(c => c.Id)
            .AsSplitQuery()
            .ToListAsync();

        return [.. cards.Select(c => new ArchivedCardDto(
            c.Id,
            c.Title,
            c.List!.Name,
            c.ArchivedAt!.Value,
            [.. c.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)]))];
    }

    private static CardDto ToDto(Card card) => new(
        card.Id,
        card.Title,
        card.Description,
        card.DueDate,
        [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
        [.. card.Assignees.OrderBy(a => a.Position).Select(a => a.UserId)],
        [.. card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))],
        card.Version,
        card.MoveCount);

    private static IEnumerable<BoardMember> Ordered(IEnumerable<BoardMember> members) =>
        members.OrderByDescending(m => m.Role).ThenBy(m => m.AddedAt).ThenBy(m => m.User!.DisplayName);
}

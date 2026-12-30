using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data;

public static class BoardQueries
{
    public static IQueryable<Board> WithDetails(IQueryable<Board> query) => query
        .Include(board => board.Owner)
        .Include(board => board.Members)
        .Include(board => board.Labels)
        .Include(board => board.Lists)
            .ThenInclude(list => list.Cards)
            .ThenInclude(card => card.Labels)
        .Include(board => board.Lists)
            .ThenInclude(list => list.Cards)
            .ThenInclude(card => card.Assignees)
        .Include(board => board.Lists)
            .ThenInclude(list => list.Cards)
            .ThenInclude(card => card.Checklist)
        .AsSplitQuery();

    public static Task<Board?> FindMemberBoardAsync(
        TaskBoardDbContext db,
        Guid boardId,
        Guid userId,
        bool details = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Board> query = db.Boards.Where(board =>
            board.Id == boardId && board.Members.Any(member => member.Id == userId));

        if (details)
        {
            query = WithDetails(query);
        }

        return query.SingleOrDefaultAsync(cancellationToken);
    }
}

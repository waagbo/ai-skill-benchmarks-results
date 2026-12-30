using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;
using TaskBoard.Web.Data;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Boards;

/// <summary>The read model of one open Board.</summary>
internal sealed class BoardDetailsEndpoints : IEndpointModule
{
    public void Map(ApiRoutes routes) => routes.Board.MapGet("", Get);

    private static async Task<BoardDetails> Get(BoardMember member, AppDbContext db)
    {
        var board = await db.Boards
            .AsNoTracking()
            .AsSplitQuery()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists.Where(l => !l.IsRemoved)).ThenInclude(l => l.Cards.Where(c => !c.IsArchived)).ThenInclude(c => c.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Checklist)
            .SingleAsync(b => b.Id == member.BoardId);

        return new BoardDetails(
            board.Id,
            board.Name,
            member.Role,
            [.. board.Members.OrderBy(m => m.User.DisplayName).Select(m => new MemberDto(m.UserId, m.User.DisplayName, m.Role))],
            [.. board.Labels.OrderBy(l => l.Name).Select(l => new LabelDto(l.Id, l.Name, l.Colour))],
            [.. board.Lists.OrderBy(l => l.Position).ThenBy(l => l.Id).Select(list => new ListDto(
                list.Id,
                list.Name,
                [.. list.Cards.OrderBy(c => c.Position).Select(card => new CardDto(
                    card.Id,
                    card.Title,
                    card.Description,
                    card.DueDate,
                    card.Version,
                    [.. card.Labels.InCardOrder(l => l.Colour, l => l.Name).Select(l => l.Id)],
                    [.. card.Assignees.OrderBy(a => a.DisplayName).Select(a => a.Id)],
                    [.. card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.IsDone))]))]))]);
    }
}

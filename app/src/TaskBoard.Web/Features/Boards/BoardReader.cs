using System.Linq.Expressions;

using Microsoft.EntityFrameworkCore;

using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

/// <summary>Turns stored boards and cards into what the client sees. The caller has checked access.</summary>
public static class BoardReader
{
    public static readonly Expression<Func<Card, CardDto>> ToCardDto = card => new CardDto(
        card.Id,
        card.ListId,
        card.Title,
        card.Description,
        card.DueDate,
        card.Version,
        card.Labels.OrderBy(link => link.Position).Select(link => link.LabelId).ToList(),
        card.Assignees.OrderBy(link => link.Position).Select(link => link.UserId).ToList(),
        card.Checklist.OrderBy(item => item.Position).Select(item => new ChecklistItemDto(item.Id, item.Text, item.Done)).ToList());

    public static async Task<BoardDto> ReadAsync(AppDbContext db, Guid boardId, BoardRole role, CancellationToken ct)
    {
        // One snapshot for the several queries, so that a card cannot show up twice or not at all.
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);

        var board = await db.Boards.AsNoTracking().SingleAsync(b => b.Id == boardId, ct);
        var labels = await db.Boards.Where(b => b.Id == boardId).SelectMany(b => b.Labels)
            .OrderBy(label => label.NormalizedName)
            .Select(label => new LabelDto(label.Id, label.Name, label.Color))
            .ToListAsync(ct);
        var members = await db.Boards.Where(b => b.Id == boardId).SelectMany(b => b.Members)
            .OrderByDescending(member => member.Role).ThenBy(member => member.User.DisplayName)
            .Select(member => new MemberDto(member.UserId, member.User.DisplayName, member.User.Email!, member.Role))
            .ToListAsync(ct);
        var lists = await db.Lists.Where(list => list.BoardId == boardId && list.RemovedAt == null)
            .OrderBy(list => list.Position)
            .Select(list => new { list.Id, list.Name })
            .ToListAsync(ct);
        var cards = (await db.Cards.AsSplitQuery()
                .Where(card => card.List.BoardId == boardId && card.ArchivedAt == null)
                .OrderBy(card => card.Position).ThenBy(card => card.Id)
                .Select(ToCardDto)
                .ToListAsync(ct))
            .ToLookup(card => card.ListId);

        return new BoardDto(
            board.Id, board.Name, role, labels, members,
            lists.Select(list => new ListDto(list.Id, list.Name, cards[list.Id].ToList())).ToList());
    }
}

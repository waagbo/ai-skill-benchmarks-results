using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

internal static class BoardReader
{
    /// <summary>The whole board as the signed-in member sees it.</summary>
    public static async Task<IResult> ReadAsync(AppDbContext db, Guid boardId, HttpContext http)
    {
        var role = BoardAccessFilter.RoleOf(http);

        var board = await db.Boards
            .AsNoTracking()
            .AsSplitQuery()
            .Where(b => b.Id == boardId)
            .Select(b => new BoardDto(
                b.Id,
                b.Name,
                role,
                b.Members
                    .OrderBy(m => m.Role != BoardRole.Owner)
                    .ThenBy(m => m.User.DisplayName)
                    .Select(m => new MemberDto(m.UserId, m.User.DisplayName, m.User.Email!, m.User.Color, m.Role))
                    .ToList(),
                b.Labels
                    .OrderBy(l => l.Name)
                    .Select(l => new LabelDto(l.Id, l.Name, l.Color))
                    .ToList(),
                b.Lists
                    .OrderBy(l => l.Position)
                    .Select(l => new ListDto(
                        l.Id,
                        l.Name,
                        l.Cards
                            .OrderBy(c => c.Position)
                            .Select(c => new CardDto(
                                c.Id,
                                c.Title,
                                c.Description,
                                c.DueDate,
                                c.Version,
                                c.Labels.OrderBy(x => x.Position).Select(x => x.LabelId).ToList(),
                                c.Checklist
                                    .OrderBy(i => i.Position)
                                    .Select(i => new ChecklistItemDto(i.Id, i.Text, i.IsDone))
                                    .ToList(),
                                c.Assignees.OrderBy(a => a.User.DisplayName).Select(a => a.UserId).ToList()))
                            .ToList()))
                    .ToList()))
            .SingleAsync(http.RequestAborted);

        return Results.Ok(board);
    }
}

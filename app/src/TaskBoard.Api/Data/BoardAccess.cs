using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Api.Data;

public static class BoardAccess
{
    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => string.Concat(parts[0][..1], parts[^1][..1]).ToUpperInvariant(),
        };
    }

    public static UserDto ToDto(this AppUser user) => new(
        user.Id,
        user.Name,
        user.Email,
        Initials(user.Name),
        user.AvatarColor);

    public static AuthUserDto ToAuthDto(this AppUser user) => new(
        user.Id,
        user.Name,
        user.Email,
        Initials(user.Name),
        user.AvatarColor);

    public static BoardMemberDto ToMemberDto(this BoardMember member) => new(
        member.User.Id,
        member.User.Name,
        member.User.Email,
        Initials(member.User.Name),
        member.User.AvatarColor,
        member.Role == BoardRole.Owner ? "Owner" : "Member");

    /// <summary>Loads a board only when the user is a member of it.</summary>
    public static Task<Board?> FindBoardForMemberAsync(this AppDbContext db, Guid boardId, Guid userId)
        => db.Boards
            .AsSplitQuery()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Labels).ThenInclude(cl => cl.Label)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Checklist)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees).ThenInclude(a => a.User)
            .FirstOrDefaultAsync(b => b.Id == boardId && b.Members.Any(m => m.UserId == userId));

    /// <summary>True when the card exists and the user is a member of the card's board.</summary>
    public static Task<bool> UserCanAccessCardAsync(this AppDbContext db, Guid cardId, Guid userId)
        => db.Cards.AnyAsync(c => c.Id == cardId && c.List.Board.Members.Any(m => m.UserId == userId));

    /// <summary>Loads a card with everything the card dialog needs, only for board members.</summary>
    public static Task<Card?> FindCardForMemberAsync(this AppDbContext db, Guid cardId, Guid userId)
        => db.Cards
            .AsSplitQuery()
            .Include(c => c.List)
            .Include(c => c.Labels).ThenInclude(cl => cl.Label)
            .Include(c => c.Checklist.OrderBy(i => i.Position))
            .Include(c => c.Assignees).ThenInclude(a => a.User)
            .FirstOrDefaultAsync(c => c.Id == cardId && c.List.Board.Members.Any(m => m.UserId == userId));

    public static CardDto ToDto(this Card card) => new(
        card.Id,
        card.ListId,
        card.Title,
        card.Description,
        card.DueDate,
        card.Position,
        card.Labels
            .OrderBy(cl => cl.Position)
            .ThenBy(cl => cl.Label.Position)
            .Select(cl => cl.Label)
            .Select(l => new LabelDto(l.Id, l.Name, l.ColorKey))
            .ToList(),
        card.Checklist
            .OrderBy(i => i.Position)
            .Select(i => new ChecklistItemDto(i.Id, i.Text, i.IsCompleted, i.Position))
            .ToList(),
        card.Assignees
            .Select(a => a.User)
            .OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
            .Select(u => u.ToDto())
            .ToList());

    public static ListDto ToDto(this BoardList list) => new(
        list.Id,
        list.Name,
        list.Position,
        list.Cards.OrderBy(c => c.Position).Select(c => c.ToDto()).ToList());

    public static BoardDto ToDto(this Board board, Guid userId) => new(
        board.Id,
        board.Name,
        board.Members.Any(m => m.UserId == userId && m.Role == BoardRole.Owner),
        board.Members
            .Select(m => m.User)
            .OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
            .Select(u => u.ToDto())
            .ToList(),
        board.Lists.OrderBy(l => l.Position).Select(l => l.ToDto()).ToList(),
        board.Labels.OrderBy(l => l.Position).Select(l => new LabelDto(l.Id, l.Name, l.ColorKey)).ToList());
}

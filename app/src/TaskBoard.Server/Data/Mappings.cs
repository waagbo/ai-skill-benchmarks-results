using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Data;

public static class Mappings
{
    public static UserDto ToDto(User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        Initials = GetInitials(user.Name)
    };

    public static LabelDto ToDto(Label label) => new()
    {
        Id = label.Id,
        Name = label.Name,
        Color = label.Color
    };

    public static ChecklistItemDto ToDto(ChecklistItem item) => new()
    {
        Id = item.Id,
        Text = item.Text,
        IsDone = item.IsDone,
        Position = item.Position
    };

    public static CardDto ToDto(Card card) => new()
    {
        Id = card.Id,
        ListId = card.ListId,
        Title = card.Title,
        Description = card.Description,
        DueDate = card.DueDate,
        Position = card.Position,
        Labels = card.Labels.OrderBy(label => label.Name).Select(ToDto).ToList(),
        Assignees = card.Assignees.OrderBy(user => user.Name).Select(ToDto).ToList(),
        Checklist = card.Checklist.OrderBy(item => item.Position).Select(ToDto).ToList()
    };

    public static TaskListDto ToDto(TaskList list) => new()
    {
        Id = list.Id,
        Name = list.Name,
        Position = list.Position,
        Cards = list.Cards.OrderBy(card => card.Position).Select(ToDto).ToList()
    };

    public static BoardDto ToDto(Board board) => new()
    {
        Id = board.Id,
        Name = board.Name,
        OwnerId = board.OwnerId,
        OwnerName = board.Owner.Name,
        Members = board.Members.OrderBy(member => member.Name).Select(ToDto).ToList(),
        Labels = board.Labels.OrderBy(label => label.Name).Select(ToDto).ToList(),
        Lists = board.Lists.OrderBy(list => list.Position).Select(ToDto).ToList()
    };

    public static BoardSummaryDto ToSummary(Board board) => new()
    {
        Id = board.Id,
        Name = board.Name,
        OwnerName = board.Owner.Name,
        MemberCount = board.Members.Count,
        CardCount = board.Lists.Sum(list => list.Cards.Count)
    };

    public static string GetInitials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length == 0
            ? "?"
            : string.Concat(parts.Take(2).Select(part => char.ToUpperInvariant(part[0])));
    }
}

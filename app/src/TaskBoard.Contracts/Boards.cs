namespace TaskBoard.Contracts;

/// <summary>For everything that is created or renamed by name alone.</summary>
public sealed record NameRequest(string Name);

public sealed record BoardSummaryDto(Guid Id, string Name);

public sealed record BoardDto(
    Guid Id,
    string Name,
    bool IsOwner,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);

public sealed record MemberDto(Guid Id, string Name, string Email, bool IsOwner);

public enum LabelColor
{
    Purple,
    Amber,
    Blue,
    Pink,
    Teal,
}

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

public sealed record ListDto(Guid Id, string Name, IReadOnlyList<CardDto> Cards);

public sealed record CardDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    int Version,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist);

public sealed record ChecklistItemDto(Guid Id, string Text, bool Done);

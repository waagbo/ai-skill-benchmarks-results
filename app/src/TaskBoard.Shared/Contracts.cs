namespace TaskBoard.Shared;

public static class Limits
{
    public const int Name = 100;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int ChecklistText = 200;
    public const int ChecklistItems = 100;
}

public static class Api
{
    /// <summary>Required on every request that changes data. A cross-site form cannot set it.</summary>
    public const string CsrfHeader = "X-TaskBoard";
}

public record LoginRequest(string Email, string Password);
public record UserDto(Guid Id, string Email, string Name);

public record BoardSummaryDto(Guid Id, string Name, IReadOnlyList<UserDto> Members);
public record LabelDto(Guid Id, string Name, string Color);
public record ChecklistItemDto(string Text, bool Done);

public record CardDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    int Version);

public record ListDto(Guid Id, string Name, IReadOnlyList<CardDto> Cards);

public record BoardDto(
    Guid Id,
    string Name,
    bool IsOwner,
    IReadOnlyList<UserDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);

public record NameRequest(string Name);
public record MoveListRequest(int Index);
public record CreateCardRequest(string Title);

/// <summary>Puts the card before <paramref name="BeforeCardId"/>, or at the end of the list when that is null.</summary>
public record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

/// <param name="ListId">Null leaves the card where it is.</param>
/// <param name="Version">The version the edit is based on; a newer one on the server is a conflict.</param>
public record UpdateCardRequest(
    string Title,
    string Description,
    DateOnly? DueDate,
    Guid? ListId,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    int Version);

public record AddMemberRequest(string Email);

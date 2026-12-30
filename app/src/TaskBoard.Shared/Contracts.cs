using System.ComponentModel.DataAnnotations;

namespace TaskBoard.Shared;

public static class Limits
{
    public const int Name = 100;
    public const int Title = 200;
    public const int Description = 10_000;
    public const int ChecklistText = 200;
    public const int ChecklistItems = 100;
}

public static class ApiHeaders
{
    /// <summary>Required on every state-changing API request. A cross-origin page cannot set it without a CORS grant.</summary>
    public const string Csrf = "X-TaskBoard";
}

public record LoginRequest(string Email, string Password);

public record UserDto(string Id, string Email, string Name);

public record BoardSummaryDto(Guid Id, string Name, bool IsOwner, IReadOnlyList<UserDto> Members);

public record DeletedBoardDto(Guid Id, string Name, DateTime DeletedAt);

public record LabelDto(Guid Id, string Name, string Color);

public record ChecklistItemDto(Guid Id, string Text, bool Done);

public record CardDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<string> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    int Version);

public record ArchivedCardDto(
    Guid Id,
    string Title,
    string Description,
    string ListName,
    DateTime ArchivedAt,
    IReadOnlyList<LabelDto> Labels);

public record ListDto(Guid Id, string Name, IReadOnlyList<CardDto> Cards);

public record BoardDto(
    Guid Id,
    string Name,
    string OwnerId,
    IReadOnlyList<UserDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);

public record NameRequest([property: Required] string Name);

public record MoveListRequest(int Position);

public record CreateCardRequest(string Title);

/// <summary>Moves a card into a list, before <paramref name="BeforeCardId"/> or at the end when null.</summary>
public record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

/// <summary>
/// <paramref name="ListId"/> is set only when the card should move to the end of another list;
/// <paramref name="FromListId"/> is then the list it was in when the user read it.
/// </summary>
public record SaveCardRequest(
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<string> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    Guid? ListId,
    Guid? FromListId,
    int Version);

public record AddMemberRequest(string Email);

public record ErrorDto(string Message);

namespace TaskBoard.Shared;

/// <summary>Longest text each field takes. The server enforces them; the forms use them too.</summary>
public static class Limits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int ChecklistText = 200;
    public const int ChecklistItems = 100;
    public const int LabelName = 40;
}

public static class Api
{
    /// <summary>Every request that changes data must carry this header, which another site cannot send.</summary>
    public const string RequestHeader = "X-TaskBoard";
}

/// <summary>The label colours of the reference design.</summary>
public enum LabelColor
{
    Purple,
    Amber,
    Blue,
    Pink,
    Teal,
}

public record LoginRequest(string Email, string Password);

public record PersonDto(Guid Id, string Name, string Email);

public record BoardSummaryDto(Guid Id, string Name, bool IsOwner);

public record BoardDto(
    Guid Id,
    string Name,
    Guid OwnerId,
    List<PersonDto> Members,
    List<LabelDto> Labels,
    List<ListDto> Lists);

public record LabelDto(Guid Id, string Name, LabelColor Color);

public record ListDto(Guid Id, string Name, List<CardDto> Cards);

public record CardDto(
    Guid Id,
    int Version,
    string Title,
    string Description,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist);

public record ChecklistItemDto(string Text, bool Done);

public record CreateBoardRequest(string Name);

public record ListNameRequest(string Name);

/// <param name="Index">The new place of the list, counted from 0.</param>
public record MoveListRequest(int Index);

public record CreateCardRequest(string Title);

/// <param name="Version">The version the user saw. A save of an older version is refused.</param>
/// <param name="Position">The place in the list, counted from 0. Null keeps the place, or means the end of a new list.</param>
public record SaveCardRequest(
    int Version,
    string Title,
    string Description,
    Guid ListId,
    int? Position,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist);

/// <param name="BeforeCardId">The card the moved card goes before. Null means the end of the list.</param>
public record MoveCardRequest(int Version, Guid ListId, Guid? BeforeCardId);

public record LabelRequest(string Name, LabelColor Color);

public record AddMemberRequest(string Email);

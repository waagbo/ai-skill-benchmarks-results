namespace TaskBoard.Shared;

public static class ApiHeaders
{
    /// <summary>
    /// Every state-changing API request must carry this header. A page on another origin cannot
    /// add it without a CORS preflight, which the server never approves.
    /// </summary>
    public const string CsrfHeader = "X-TaskBoard-Request";
}

public static class Limits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int ChecklistText = 300;
    public const int ChecklistItems = 100;
    public const int LabelName = 30;
}

public enum LabelColor
{
    Purple,
    Yellow,
    Blue,
    Pink,
    Teal,
    Green,
    Red,
    Gray,
}

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Email, string DisplayName);

public sealed record MemberDto(Guid UserId, string DisplayName, string Email, bool IsOwner);

public sealed record BoardSummaryDto(Guid Id, string Name, List<MemberDto> Members);

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

public sealed record CardSummaryDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    int ChecklistDone,
    int ChecklistTotal);

public sealed record ListDto(Guid Id, string Name, List<CardSummaryDto> Cards);

public sealed record BoardDto(
    Guid Id,
    string Name,
    bool IsOwner,
    List<MemberDto> Members,
    List<LabelDto> Labels,
    List<ListDto> Lists);

public sealed record ChecklistItemDto(Guid? Id, string Text, bool IsDone);

public sealed record CardDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist,
    int Version);

public sealed record CreateBoardRequest(string Name);

public sealed record CreateListRequest(string Name);

public sealed record RenameListRequest(string Name);

/// <param name="Index">Zero-based target position among the lists of the board.</param>
public sealed record MoveListRequest(int Index);

public sealed record CreateCardRequest(string Title);

/// <param name="ListId">Target list.</param>
/// <param name="BeforeCardId">Card in the target list to insert before; null appends at the end.</param>
public sealed record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

/// <param name="ListId">
/// List to move the card to, or null to leave it where it is. The card goes to the end of the new list.
/// </param>
/// <param name="Version">The <see cref="CardDto.Version"/> the edit is based on.</param>
public sealed record UpdateCardRequest(
    string Title,
    string Description,
    DateOnly? DueDate,
    Guid? ListId,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist,
    int Version);

public sealed record AddMemberRequest(string Email);

public sealed record CreateLabelRequest(string Name, LabelColor Color);

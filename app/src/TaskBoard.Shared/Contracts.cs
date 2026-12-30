namespace TaskBoard.Shared;

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Email, string Name);

public enum BoardRole
{
    Member = 0,
    Owner = 1,
}

/// <summary>The label colours of the reference design. There are no custom colours.</summary>
public enum LabelColor
{
    Purple = 0,
    Amber = 1,
    Blue = 2,
    Pink = 3,
    Teal = 4,
}

public sealed record BoardSummary(Guid Id, string Name, BoardRole Role, List<MemberDto> Members);

public sealed record MemberDto(Guid UserId, string Name, string Email, BoardRole Role);

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

public sealed record BoardDto(
    Guid Id,
    string Name,
    BoardRole Role,
    List<MemberDto> Members,
    List<LabelDto> Labels,
    List<ListDto> Lists);

public sealed record ListDto(Guid Id, string Name, List<CardSummary> Cards);

public sealed record CardSummary(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    int ChecklistDone,
    int ChecklistTotal);

/// <summary>Id is null for an item that has not been saved yet.</summary>
public sealed record ChecklistItemDto(Guid? Id, string Text, bool Done);

public sealed record CardDetail(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist,
    int Version);

/// <summary>
/// Saves the card dialog. <paramref name="Move"/> is only set when the user picked another list or
/// position, so that saving text does not undo a move somebody else made in the meantime.
/// </summary>
public sealed record UpdateCardRequest(
    string Title,
    string Description,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist,
    int Version,
    MoveCardRequest? Move);

/// <summary>Puts a card into a list, in front of <paramref name="BeforeCardId"/> or last when that is null.</summary>
public sealed record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

public sealed record MoveListRequest(int Position);

public sealed record CreateBoardRequest(string Name);

public sealed record CreateListRequest(string Name);

public sealed record RenameListRequest(string Name);

public sealed record CreateCardRequest(string Title);

public sealed record AddMemberRequest(string Email);

public sealed record CreateLabelRequest(string Name, LabelColor Color);

public sealed record RenameLabelRequest(string Name);

public sealed record ArchivedCardDto(Guid Id, string Title, string ListName, DateTimeOffset ArchivedAt);

public sealed record ApiError(string Message);

public static class Limits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int LabelName = 30;
    public const int ChecklistText = 200;
    public const int ChecklistItems = 100;
}

public static class ApiHeaders
{
    /// <summary>
    /// Required on every request that changes data. A page on another origin cannot set it without
    /// a CORS preflight, which the server does not grant.
    /// </summary>
    public const string CsrfName = "X-TaskBoard";
    public const string CsrfValue = "1";
}

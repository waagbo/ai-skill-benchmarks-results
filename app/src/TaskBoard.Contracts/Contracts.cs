namespace TaskBoard.Contracts;

/// <summary>Field limits, enforced by the server and applied to the inputs in the client.</summary>
public static class Limits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int CardDescription = 10_000;
    public const int ChecklistItemText = 300;
    public const int ChecklistItems = 100;
    public const int LabelName = 40;
}

public static class ApiHeaders
{
    /// <summary>
    /// Required on every state-changing API request. A page on another origin cannot send a
    /// custom header without a CORS preflight, which this application never approves.
    /// </summary>
    public const string Name = "X-TaskBoard";
}

public static class LabelColors
{
    public static readonly IReadOnlyList<string> All =
        ["purple", "amber", "blue", "pink", "teal", "green", "red", "grey"];
}

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Email, string DisplayName, string AvatarColor);

public sealed record BoardSummaryDto(Guid Id, string Name, IReadOnlyList<UserDto> Members);

public sealed record BoardDto(
    Guid Id,
    string Name,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);

public sealed record MemberDto(UserDto User, bool IsOwner);

public sealed record LabelDto(Guid Id, string Name, string Color);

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

public sealed record ChecklistItemDto(Guid Id, string Text, bool IsDone);

public sealed record CreateBoardRequest(string Name);

public sealed record CreateListRequest(string Name);

public sealed record RenameListRequest(string Name);

/// <param name="Offset">Places to move: -1 is one to the left, 1 one to the right.</param>
public sealed record MoveListRequest(int Offset);

public sealed record CreateCardRequest(string Title);

/// <param name="ListId">Target list.</param>
/// <param name="BeforeCardId">Card to insert in front of; <c>null</c> appends to the end of the list.</param>
public sealed record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

/// <param name="Version">The version the edit is based on; a stale version is rejected.</param>
/// <param name="MoveToListId">Set only when the user picked another list.</param>
public sealed record UpdateCardRequest(
    int Version,
    string Title,
    string Description,
    DateOnly? DueDate,
    Guid? MoveToListId,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist);

public sealed record CreateLabelRequest(string Name, string Color);

public sealed record AddMemberRequest(string Email);

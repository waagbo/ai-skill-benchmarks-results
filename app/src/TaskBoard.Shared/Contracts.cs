namespace TaskBoard.Shared;

/// <summary>A board member as shown in avatars, member lists and assignee pickers.</summary>
public sealed record UserDto(
    Guid Id,
    string Name,
    string Email,
    string Initials,
    string AvatarColor);

/// <summary>The signed-in user.</summary>
public sealed record AuthUserDto(
    Guid Id,
    string Name,
    string Email,
    string Initials,
    string AvatarColor);

public sealed record LoginRequest(string Email, string Password);

public sealed record LoginResponse(AuthUserDto User);

/// <summary>A board as shown on the overview.</summary>
public sealed record BoardSummaryDto(
    Guid Id,
    string Name,
    int CardCount,
    int ListCount,
    IReadOnlyList<UserDto> Members);

/// <summary>Everything the board page needs at once.</summary>
public sealed record BoardDto(
    Guid Id,
    string Name,
    bool IsOwner,
    IReadOnlyList<UserDto> Members,
    IReadOnlyList<ListDto> Lists,
    IReadOnlyList<LabelDto> Labels);

public sealed record ListDto(
    Guid Id,
    string Name,
    int Position,
    IReadOnlyList<CardDto> Cards);

public sealed record CardDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    int Position,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ChecklistItemDto> Checklist,
    IReadOnlyList<UserDto> Assignees);

public sealed record LabelDto(Guid Id, string Name, string ColorKey);

public sealed record ChecklistItemDto(Guid Id, string Text, bool IsCompleted, int Position);

public sealed record BoardMemberDto(
    Guid Id,
    string Name,
    string Email,
    string Initials,
    string AvatarColor,
    string Role);

public sealed record CreateBoardRequest(string Name);

public sealed record CreateListRequest(string Name);

public sealed record RenameListRequest(string Name);

public sealed record MoveListRequest(int Offset);

public sealed record CreateCardRequest(string Title);

public sealed record MoveCardRequest(Guid ToListId, int ToIndex);

/// <summary>A checklist row sent from the card dialog when the card is saved.</summary>
public sealed record ChecklistItemUpdate(Guid? Id, string Text, bool IsCompleted);

public sealed record UpdateCardRequest(
    string Title,
    string Description,
    DateOnly? DueDate,
    Guid ListId,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemUpdate> Checklist);

public sealed record AddMemberRequest(string Email);

public sealed record ApiError(string Message);

/// <summary>Stable colour keys shared by the server and the stylesheets.</summary>
public static class LabelColors
{
    public const string Content = "content";
    public const string Design = "design";
    public const string Development = "development";
    public const string Marketing = "marketing";
    public const string Research = "research";
}

public static class AvatarColors
{
    // Values match the Fluent UI AvatarColor enum names, so the client can show them directly.
    public const string Green = "Seafoam";
    public const string Peach = "Peach";
    public const string Blue = "Blue";
    public const string Plum = "Lilac";
}

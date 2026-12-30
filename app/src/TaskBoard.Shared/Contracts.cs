namespace TaskBoard.Shared;

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Name, string Email, int Color);

/// <param name="UserId">Whom the token is for, or null without a session.</param>
public sealed record AntiforgeryDto(string Token, Guid? UserId = null);

public static class ApiHeaders
{
    public const string Antiforgery = "X-XSRF-TOKEN";
}

public sealed record BoardSummaryDto(Guid Id, string Name);

public sealed record MemberDto(Guid Id, string Name, string Email, int Color, bool IsOwner);

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

/// <summary>A card as the board shows it.</summary>
/// <param name="Placement">Sent back with a drag, so that a card someone else moved is not dragged again.</param>
public sealed record CardDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? Due,
    int ChecklistDone,
    int ChecklistTotal,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    int Placement);

public sealed record ListDto(Guid Id, string Name, IReadOnlyList<CardDto> Cards);

/// <param name="Members">The owner first, then the others by name.</param>
public sealed record BoardDto(
    Guid Id,
    string Name,
    bool IsOwner,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);

public sealed record CreateBoardRequest(string Name);

public sealed record CreatedDto(Guid Id);

public sealed record ListNameRequest(string Name);

public sealed record CreateCardRequest(string Title);

/// <summary>Moves a list one place.</summary>
public sealed record MoveListRequest(bool Right);

/// <param name="Id">Null for an item that is new.</param>
public sealed record ChecklistItemDto(Guid? Id, string Text, bool Done);

/// <summary>A card as its dialog shows it.</summary>
/// <param name="Version">Sent back with a save, so that a save over someone else's change is refused.</param>
public sealed record CardDetailDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? Due,
    Guid ListId,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    int Version,
    bool Archived);

public sealed record SaveCardRequest(
    string Title,
    string Description,
    DateOnly? Due,
    Guid ListId,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    int Version);

/// <summary>A drag.</summary>
/// <param name="ListId">The list the card was dropped in.</param>
/// <param name="OverCardId">The card it was dropped on, or null below the last card.</param>
public sealed record MoveCardRequest(Guid ListId, Guid? OverCardId, int Placement);

public sealed record ArchivedCardDto(Guid Id, string Title, string ListName);

public sealed record CreateLabelRequest(string Name, LabelColor Color);

public sealed record RenameLabelRequest(string Name);

public sealed record AddMemberRequest(string Email);

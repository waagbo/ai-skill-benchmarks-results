using System.Text.Json.Serialization;

namespace TaskBoard.Shared;

public sealed record LoginRequest(string Email, string Password);

/// <param name="IdleSeconds">How long ago the person last typed or clicked.</param>
public sealed record RenewSessionRequest(int IdleSeconds);

public sealed record UserDto(Guid Id, string Name, string Email, int Color);

/// <param name="UserId">Whom the token is for, or null without a session.</param>
public sealed record AntiforgeryDto(string Token, Guid? UserId = null);

public static class ApiHeaders
{
    public const string Antiforgery = "X-XSRF-TOKEN";

    /// <summary>On a request that the client sends by itself. It does not renew the session.</summary>
    public const string Automatic = "X-Automatic-Request";

    /// <summary>Whom the screen shows. A request is refused when the cookie is someone else's by now.</summary>
    public const string User = "X-User-Id";
}

public sealed record BoardSummaryDto(Guid Id, string Name);

/// <summary>What someone is on a board. A viewer only reads.</summary>
public enum BoardRole
{
    Viewer,
    Editor,
    Owner,
}

public sealed record MemberDto(Guid Id, string Name, string Email, int Color, BoardRole Role)
{
    [JsonIgnore]
    public bool IsOwner => Role == BoardRole.Owner;
}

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
    int Placement)
{
    public int CommentCount { get; init; }
}

public sealed record ListDto(Guid Id, string Name, IReadOnlyList<CardDto> Cards);

/// <param name="Role">What the one who asks is on the board.</param>
/// <param name="Members">The owner first, then the others by name.</param>
public sealed record BoardDto(
    Guid Id,
    string Name,
    BoardRole Role,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists)
{
    /// <summary>Rises with every change to the board.</summary>
    public long Revision { get; init; }

    [JsonIgnore]
    public bool IsOwner => Role == BoardRole.Owner;

    [JsonIgnore]
    public bool CanEdit => Role != BoardRole.Viewer;
}

public sealed record RevisionDto(long Revision);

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
    bool Archived)
{
    /// <summary>Oldest first. Deleted ones are left out.</summary>
    public IReadOnlyList<CommentDto> Comments { get; init; } = [];
}

/// <param name="Mine">Whether the one who asks wrote it.</param>
public sealed record CommentDto(
    Guid Id, string Text, string AuthorName, int AuthorColor, DateTimeOffset CreatedAt, bool Mine);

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

public sealed record AddMemberRequest(string Email, BoardRole Role = BoardRole.Editor);

public sealed record SetRoleRequest(BoardRole? Role);

public sealed record CreateCommentRequest(string Text);

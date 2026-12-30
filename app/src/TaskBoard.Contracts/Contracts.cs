namespace TaskBoard.Contracts;

/// <summary>Longest text the server accepts, per field. The client uses the same numbers on its inputs.</summary>
public static class Limits
{
    public const int BoardName = 100;
    public const int ListName = 100;
    public const int CardTitle = 200;
    public const int Description = 10_000;
    public const int LabelName = 50;
    public const int ChecklistText = 500;
    public const int ChecklistItems = 100;
}

public static class ApiHeaders
{
    /// <summary>
    /// Sent with every request that changes data. A page on another origin cannot add a custom
    /// header without a CORS preflight, which the server never approves.
    /// </summary>
    public const string CsrfName = "X-TaskBoard";
    public const string CsrfValue = "1";
}

public enum BoardRole { Member, Owner }

public enum LabelColor { Purple, Yellow, Blue, Pink, Teal, Green, Red, Grey }

public record LoginRequest(string Email, string Password);

public record UserDto(Guid Id, string Email, string Name);

public record BoardSummaryDto(Guid Id, string Name);

public record CreateBoardRequest(string Name);

public record BoardDto(
    Guid Id,
    string Name,
    BoardRole Role,
    List<MemberDto> Members,
    List<LabelDto> Labels,
    List<ListDto> Lists);

public record MemberDto(Guid UserId, string Name, string Email, BoardRole Role);

public record LabelDto(Guid Id, string Name, LabelColor Color);

public record ListDto(Guid Id, string Name, List<CardSummaryDto> Cards);

/// <summary>What the board shows of a card, and what the filter searches.</summary>
public record CardSummaryDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    int ChecklistDone,
    int ChecklistTotal);

public record CardDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist,
    int Version);

public record ChecklistItemDto(string Text, bool Done);

/// <summary>
/// The whole card as the dialog saves it. <see cref="ListId"/> is only set when the user picked
/// another list, so saving does not undo a move somebody else made in the meantime.
/// </summary>
public record UpdateCardRequest(
    string Title,
    string Description,
    DateOnly? DueDate,
    Guid? ListId,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist,
    int Version);

public record CreateListRequest(string Name);

public record RenameListRequest(string Name);

public record MoveListRequest(int Index);

public record CreateCardRequest(string Title);

/// <summary>Puts a card into a list, before <see cref="BeforeCardId"/>, or at the end when that is null.</summary>
public record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

public record CreateLabelRequest(string Name, LabelColor Color);

public record AddMemberRequest(string Email);

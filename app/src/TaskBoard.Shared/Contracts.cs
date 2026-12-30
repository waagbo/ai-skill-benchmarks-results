namespace TaskBoard.Shared;

public record LoginRequest(string Email, string Password);

public record UserDto(Guid Id, string Name, string Email);

/// <summary>The body of every refused request.</summary>
public record ErrorDto(string Code, string Message);

public record BoardSummary(Guid Id, string Name);

public record OverviewDto(List<BoardSummary> Boards, List<BoardSummary> DeletedBoards);

/// <summary>The client chooses the id, so that sending the same request again adds nothing.</summary>
public record CreateBoardRequest(Guid Id, string Name);

public record MemberDto(Guid Id, string Name, bool IsOwner);

public record BoardDto(Guid Id, string Name, bool IsOwner, List<MemberDto> Members, List<LabelDto> Labels, List<ListDto> Lists);

/// <summary>The five colours of the reference design.</summary>
public enum LabelColor
{
    Purple,
    Orange,
    Blue,
    Pink,
    Teal,
}

public record LabelDto(Guid Id, string Name, LabelColor Color);

public record CreateLabelRequest(Guid Id, string Name, LabelColor Color);

public record ListDto(Guid Id, string Name, List<CardDto> Cards);

public record CardDto(
    Guid Id, string Title, string Description, DateOnly? DueDate, List<Guid> LabelIds, List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist, int Version);

public record ChecklistItemDto(Guid Id, string Text, bool Done);

/// <summary>
/// Everything the card dialog saves. Refused when the card is no longer at <paramref name="Version"/>.
/// <paramref name="ChangeId"/> names this change, so that sending it again is not refused.
/// </summary>
public record UpdateCardRequest(
    Guid ChangeId, int Version, string Title, string Description, Guid ListId, DateOnly? DueDate,
    List<Guid> LabelIds, List<Guid> AssigneeIds, List<ChecklistItemDto> Checklist);

public record CreateListRequest(Guid Id, string Name);

/// <summary>Refused when the name is no longer <paramref name="ExpectedName"/>.</summary>
public record RenameRequest(string Name, string ExpectedName);

/// <summary>Where the list goes, counted from the left, starting at 0.</summary>
public record MoveListRequest(int Index);

public record CreateCardRequest(Guid Id, string Title);

public record AddMemberRequest(string Email);

/// <summary>A drag: the card goes above <paramref name="BeforeCardId"/>, or to the bottom of the list.</summary>
public record MoveCardRequest(Guid ChangeId, int Version, Guid ListId, Guid? BeforeCardId);

public record ArchivedCardDto(Guid Id, string Title, string ListName);

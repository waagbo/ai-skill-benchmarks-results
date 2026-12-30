namespace TaskBoard.Contracts;

public sealed record BoardSummary(Guid Id, string Name);

public sealed record CreateBoardRequest(string Name);

/// <summary>Everything the board page shows.</summary>
public sealed record BoardDetail(
    Guid Id, string Name, BoardRole Role, MemberDto[] Members, LabelDto[] Labels, ListDto[] Lists, long Revision = 0);

/// <summary>How far a board has come; it is fetched again only when this has moved.</summary>
public sealed record BoardRevision(long Revision);

public sealed record MemberDto(Guid UserId, string Name, string Email, BoardRole Role);

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

public sealed record ListDto(Guid Id, string Name, CardSummary[] Cards);

/// <summary>A card on the board. Label and assignee ids are in the order they were added.</summary>
public sealed record CardSummary(
    Guid Id, string Title, string Description, DateOnly? DueDate, int Version,
    Guid[] LabelIds, Guid[] AssigneeIds, int ChecklistDone, int ChecklistTotal, int CommentCount = 0);

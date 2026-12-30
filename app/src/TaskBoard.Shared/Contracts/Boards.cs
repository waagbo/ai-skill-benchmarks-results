namespace TaskBoard.Shared;

public sealed record BoardSummary(Guid Id, string Name);

public sealed record CreateBoardRequest(string Name);

public sealed record BoardDto(
    Guid Id, string Name, bool IsOwner, MemberDto[] Members, LabelDto[] Labels, ListDto[] Lists);

public sealed record MemberDto(Guid UserId, string DisplayName, string Email, bool IsOwner);

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

/// <summary>A list with the cards that are on the board, in order.</summary>
public sealed record ListDto(Guid Id, string Name, CardDto[] Cards);

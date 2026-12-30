using TaskBoard.Rules;

namespace TaskBoard.Contracts;

public sealed record CreateBoardRequest(string Name);

/// <summary>A Board as the overview shows it.</summary>
public sealed record BoardSummary(Guid Id, string Name);

public sealed record BoardMember(Guid UserId, string Name, BoardRole Role);

using TaskBoard.Contracts.Lists;
using TaskBoard.Rules.Boards;

namespace TaskBoard.Contracts.Boards;

public sealed record BoardSummary(Guid Id, string Name);

public sealed partial record BoardDetail(Guid Id, string Name, BoardRole Role, IReadOnlyList<BoardMember> Members, IReadOnlyList<ListSummary> Lists);

/// <summary>A Member of a Board. The Owner comes first, then the others by name.</summary>
public sealed record BoardMember(Guid UserId, string Name, string Email, BoardRole Role);

public sealed record CreateBoardRequest(string Name)
{
    public const int MaxNameLength = 100;
}

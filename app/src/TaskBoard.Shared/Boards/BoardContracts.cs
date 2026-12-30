using TaskBoard.Shared.Labels;
using TaskBoard.Shared.Lists;
using TaskBoard.Shared.Members;

namespace TaskBoard.Shared.Boards;

public record CreateBoardRequest(string Name);

/// <summary>A Board on the overview.</summary>
public record BoardSummary(Guid Id, string Name);

/// <summary>Everything the Board page shows.</summary>
public record BoardDetails
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required IReadOnlyList<MemberInfo> Members { get; init; }
    public required IReadOnlyList<LabelInfo> Labels { get; init; }

    /// <summary>In the order of the Board.</summary>
    public required IReadOnlyList<ListInfo> Lists { get; init; }
}

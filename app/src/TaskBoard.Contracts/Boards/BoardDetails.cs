using TaskBoard.Contracts.Labels;
using TaskBoard.Contracts.Lists;

namespace TaskBoard.Contracts.Boards;

/// <summary>
/// An open board: what is current on it, without removed lists and archived cards. Members and labels are in
/// alphabetical order, lists from left to right.
/// </summary>
public sealed record BoardDetails(
    Guid Id,
    string Name,
    Guid OwnerId,
    BoardMember[] Members,
    LabelDetails[] Labels,
    ListDetails[] Lists);

public sealed record BoardMember(Guid UserId, string DisplayName);

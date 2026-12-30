using System.ComponentModel.DataAnnotations;

namespace TaskBoard.Shared;

/// <summary>A board on the overview.</summary>
/// <param name="Id">The board.</param>
/// <param name="Name">Its name.</param>
/// <param name="Role">The role of the signed-in user on it.</param>
public sealed record BoardSummary(Guid Id, string Name, BoardRole Role);

public sealed record CreateBoardRequest([Required, StringLength(FieldLimits.BoardName)] string Name);

/// <summary>Everything that the board page shows. The client filters the cards itself.</summary>
/// <param name="Id">The board.</param>
/// <param name="Name">Its name.</param>
/// <param name="Role">The role of the signed-in user on it.</param>
/// <param name="Members">The owner first, then by name. Removed members are left out.</param>
/// <param name="Labels">The labels of the board, by name.</param>
/// <param name="Lists">In board order.</param>
public sealed record BoardDetails(
    Guid Id,
    string Name,
    BoardRole Role,
    IReadOnlyList<MemberInfo> Members,
    IReadOnlyList<LabelInfo> Labels,
    IReadOnlyList<ListDetails> Lists);

public sealed record MemberInfo(Guid UserId, string DisplayName, string Email, BoardRole Role);

public sealed record AddMemberRequest([Required, StringLength(256)] string Email);

public sealed record LabelInfo(Guid Id, string Name, LabelColor Color);

public sealed record CreateLabelRequest(
    [Required, StringLength(FieldLimits.LabelName)] string Name,
    [Required, EnumDataType(typeof(LabelColor))] LabelColor? Color);

public sealed record RenameLabelRequest([Required, StringLength(FieldLimits.LabelName)] string Name);

/// <param name="Id">The list.</param>
/// <param name="Name">Its name.</param>
/// <param name="Cards">In list order. Archived cards are left out.</param>
public sealed record ListDetails(Guid Id, string Name, IReadOnlyList<CardSummary> Cards);

public sealed record CreateListRequest([Required, StringLength(FieldLimits.ListName)] string Name);

public sealed record RenameListRequest([Required, StringLength(FieldLimits.ListName)] string Name);

/// <param name="BeforeListId">The list that the moved list goes in front of, or null for the end.</param>
public sealed record MoveListRequest(Guid? BeforeListId);

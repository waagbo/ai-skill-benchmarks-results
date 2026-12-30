namespace TaskBoard.Shared.Contracts;

public record BoardSummaryDto(Guid Id, string Name);

public record CreateBoardRequest(string Name);

public record BoardDto(Guid Id, string Name, BoardRole Role, List<MemberDto> Members, List<LabelDto> Labels, List<ListDto> Lists);

public record MemberDto(Guid Id, string Name, string Email, bool IsOwner);

public record LabelDto(Guid Id, string Name, LabelColor Color);

public record ListDto(Guid Id, string Name, List<CardDto> Cards);

public record CardDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    int Version,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds,
    List<ChecklistItemDto> Checklist);

public record ChecklistItemDto(Guid Id, string Text, bool Done);

public record ListNameRequest(string Name);

/// <summary>-1 moves a list one place left, 1 one place right.</summary>
public record MoveListRequest(int Offset);

public record AddCardRequest(string Title);

/// <param name="Index">The position among the cards of the target list, from 0.</param>
/// <param name="Version">The version of the card the move started from.</param>
public record MoveCardRequest(Guid ListId, int Index, int Version);

/// <summary>Everything the card dialog can change, saved in one go.</summary>
/// <param name="Version">The version of the card the dialog was filled from.</param>
public record SaveCardRequest(
    int Version,
    string Title,
    string Description,
    Guid ListId,
    DateOnly? DueDate,
    List<ChecklistItemDraft> Checklist,
    List<Guid> LabelIds,
    List<Guid> AssigneeIds);

/// <param name="Id">Null for an item that is new. Items that are left out are removed.</param>
public record ChecklistItemDraft(Guid? Id, string Text, bool Done);

public record AddLabelRequest(string Name, LabelColor Color);

public record RenameLabelRequest(string Name);

public record ArchiveCardRequest(int Version);

public record RestoreCardRequest(Guid ListId, int Version);

public record ArchivedCardDto(
    Guid Id,
    string Title,
    List<Guid> LabelIds,
    DateOnly? DueDate,
    Guid ListId,
    string ListName,
    bool ListRemoved,
    DateTimeOffset ArchivedAt,
    int Version);

public record AddMemberRequest(string Email);

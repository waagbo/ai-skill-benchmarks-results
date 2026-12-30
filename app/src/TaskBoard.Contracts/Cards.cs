namespace TaskBoard.Contracts;

public sealed record AddCardRequest(string Title);

/// <summary>Puts a card before another, or at the end of the list. Version is the one the user saw.</summary>
public sealed record MoveCardRequest(int Version, Guid ListId, Guid? BeforeCardId);

/// <summary>A card as the dialog edits it.</summary>
public sealed record CardDetail(
    Guid Id, Guid ListId, string Title, string Description, DateOnly? DueDate, int Version,
    ChecklistItemDto[] Checklist, Guid[] LabelIds, Guid[] AssigneeIds);

/// <summary>Everything Save sends. Version is the one the dialog was opened with.</summary>
public sealed record SaveCardRequest(
    int Version, string Title, string Description, Guid ListId, DateOnly? DueDate,
    ChecklistItemDto[] Checklist, Guid[] LabelIds, Guid[] AssigneeIds);

/// <summary>One checklist item; a new one has no id yet.</summary>
public sealed record ChecklistItemDto(Guid? Id, string Text, bool Done);

/// <summary>For archiving and restoring: the version of the card the user saw.</summary>
public sealed record CardVersionRequest(int Version);

public sealed record ArchivedCard(
    Guid Id, string Title, Guid[] LabelIds, string ListName, DateTimeOffset ArchivedAt, int Version);

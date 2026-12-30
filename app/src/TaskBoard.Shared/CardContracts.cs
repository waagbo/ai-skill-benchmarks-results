using System.ComponentModel.DataAnnotations;

namespace TaskBoard.Shared;

/// <summary>A card on the board.</summary>
/// <param name="Id">The card.</param>
/// <param name="Title">Its title.</param>
/// <param name="Description">Not shown on the board, but the text filter searches it.</param>
/// <param name="DueDate">The client decides whether it is overdue, by the date of the user.</param>
/// <param name="LabelIds">In the order on the card.</param>
/// <param name="AssigneeIds">Members of the board only, by name.</param>
/// <param name="ChecklistDone">Ticked items.</param>
/// <param name="ChecklistTotal">All items. 0 means that the card has no checklist.</param>
public sealed record CardSummary(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    int ChecklistDone,
    int ChecklistTotal);

public sealed record CreateCardRequest([Required, StringLength(FieldLimits.CardTitle)] string Title);

/// <summary>The fields of the card dialog.</summary>
/// <param name="Id">The card.</param>
/// <param name="ListId">The list that the card is in.</param>
/// <param name="Title">Its title.</param>
/// <param name="Description">Can be empty.</param>
/// <param name="DueDate">Can be absent.</param>
/// <param name="LabelIds">In the order on the card.</param>
/// <param name="AssigneeIds">Members of the board only, by name.</param>
/// <param name="Checklist">In order. Removed items are left out.</param>
/// <param name="ArchivedAt">Set if the card has been removed from the board.</param>
/// <param name="Version">To send back in <see cref="SaveCardRequest"/>.</param>
public sealed record CardDetails(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemInfo> Checklist,
    DateTimeOffset? ArchivedAt,
    int Version);

public sealed record ChecklistItemInfo(Guid Id, string Text, bool IsDone);

/// <summary>Saves the card dialog as a whole. What is left out of a collection is taken off the card.</summary>
/// <param name="Version">
/// The version that the user edited. If the card has another one now, the save is refused with 409.
/// </param>
/// <param name="Title">The new title.</param>
/// <param name="Description">Can be empty.</param>
/// <param name="ListId">Another list than before moves the card to the end of that list.</param>
/// <param name="DueDate">Null for no due date.</param>
/// <param name="LabelIds">In the order on the card.</param>
/// <param name="AssigneeIds">Members of the board.</param>
/// <param name="Checklist">All items, in order.</param>
public sealed record SaveCardRequest(
    [Required] int? Version,
    [Required, StringLength(FieldLimits.CardTitle)] string Title,
    [Required(AllowEmptyStrings = true), StringLength(FieldLimits.CardDescription)] string Description,
    Guid ListId,
    DateOnly? DueDate,
    [Required] IReadOnlyList<Guid> LabelIds,
    [Required] IReadOnlyList<Guid> AssigneeIds,
    [Required] IReadOnlyList<ChecklistItemEdit> Checklist);

/// <param name="Id">Null for a new item.</param>
/// <param name="Text">The text of the item.</param>
/// <param name="IsDone">Whether it is ticked.</param>
public sealed record ChecklistItemEdit(
    Guid? Id,
    [Required, StringLength(FieldLimits.ChecklistItemText)] string Text,
    bool IsDone);

/// <summary>A move on the board, by drag and drop or by keyboard.</summary>
/// <param name="FromListId">
/// The list that the user saw the card in. If the card is in another one now, the move is refused with 409.
/// </param>
/// <param name="ListId">The list that the card goes to. Can be the same one.</param>
/// <param name="BeforeCardId">
/// The card that the moved card goes in front of, or null for the end. A card, not an index, so that a move
/// on a filtered board means what the user saw.
/// </param>
public sealed record MoveCardRequest(Guid FromListId, Guid ListId, Guid? BeforeCardId);

public sealed record ArchivedCard(Guid Id, string Title, string ListName, DateTimeOffset ArchivedAt);

namespace TaskBoard.Contracts.Cards;

/// <summary>A card as the board shows it, plus the description, which the text filter searches.</summary>
/// <param name="LabelIds">In the order the labels were added. See <c>BoardDetails.Labels</c>.</param>
/// <param name="AssigneeIds">In no particular order. See <c>BoardDetails.Members</c>.</param>
public sealed record CardSummary(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    Guid[] LabelIds,
    Guid[] AssigneeIds,
    int ChecklistDone,
    int ChecklistTotal);

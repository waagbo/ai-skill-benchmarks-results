namespace TaskBoard.Shared.Cards;

/// <summary>What a Card shows on the Board.</summary>
public record CardSummary
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }

    /// <summary>Not shown on the Board. The text filter searches it.</summary>
    public string Description { get; init; } = "";

    public DateOnly? DueDate { get; init; }
    public ChecklistProgress? Checklist { get; init; }

    /// <summary>In the order they are shown. The names and colours are on the Board.</summary>
    public IReadOnlyList<Guid> LabelIds { get; init; } = [];

    /// <summary>User ids of the Members in <c>BoardDetails.Members</c>.</summary>
    public IReadOnlyList<Guid> AssigneeIds { get; init; } = [];

    /// <summary>Its place in the List. A drag sends it back, see <see cref="MoveCardRequest"/>.</summary>
    public required string Rank { get; init; }
}

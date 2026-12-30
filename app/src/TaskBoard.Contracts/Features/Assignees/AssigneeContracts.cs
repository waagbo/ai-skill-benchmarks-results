namespace TaskBoard.Contracts.Cards;

public sealed partial record CardSummary
{
    /// <summary>The user ids of the Members assigned to the Card.</summary>
    public IReadOnlyList<Guid> AssigneeIds { get; set; } = [];
}

public sealed partial record CardFields
{
    /// <summary>The user ids of the Assignees. Only Members of the Board are accepted.</summary>
    public IReadOnlyList<Guid> AssigneeIds { get; set; } = [];
}

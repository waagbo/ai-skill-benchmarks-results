namespace TaskBoard.Contracts;

public sealed partial record CardData
{
    /// <summary>
    /// The Members assigned to the Card, by user id. Their names are in <see cref="BoardView.Members"/>. Replace
    /// the list to change it: copies of the Card share it.
    /// </summary>
    public IReadOnlyList<Guid> AssigneeIds { get; set; } = [];
}

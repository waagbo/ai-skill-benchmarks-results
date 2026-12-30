namespace TaskBoard.Contracts;

public sealed record ChecklistProgress(int Done, int Total)
{
    public bool IsComplete => Done == Total;

    /// <returns>Null when there are no items, so that nothing is shown.</returns>
    public static ChecklistProgress? Of(IReadOnlyCollection<ChecklistItemDto> items) =>
        items.Count == 0 ? null : new ChecklistProgress(items.Count(i => i.Done), items.Count);

    public override string ToString() => $"{Done} of {Total}";
}

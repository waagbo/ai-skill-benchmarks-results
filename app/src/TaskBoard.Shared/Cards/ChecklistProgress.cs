namespace TaskBoard.Shared.Cards;

/// <summary>How far a Checklist is. A Card without items has none.</summary>
public record ChecklistProgress(int Done, int Total)
{
    public bool IsComplete => Done == Total;

    /// <param name="ticks">Of each item, whether it is ticked.</param>
    public static ChecklistProgress? Of(IReadOnlyCollection<bool> ticks) =>
        ticks.Count == 0 ? null : new(ticks.Count(done => done), ticks.Count);

    public override string ToString() => $"{Done} of {Total}";
}

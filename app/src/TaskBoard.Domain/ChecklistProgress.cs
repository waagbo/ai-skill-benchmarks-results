namespace TaskBoard.Domain;

/// <summary>How many of a Checklist's items are ticked.</summary>
public readonly record struct ChecklistProgress(int Done, int Total)
{
    public bool IsComplete => Total > 0 && Done == Total;

    /// <param name="ticked">Whether each item is ticked.</param>
    public static ChecklistProgress Of(IEnumerable<bool> ticked)
    {
        int done = 0, total = 0;
        foreach (var isDone in ticked)
        {
            total++;
            done += isDone ? 1 : 0;
        }

        return new(done, total);
    }
}

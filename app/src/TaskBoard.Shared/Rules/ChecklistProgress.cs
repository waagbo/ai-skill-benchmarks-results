namespace TaskBoard.Shared.Rules;

/// <summary>How far a Checklist has come: <see cref="Done"/> of its <see cref="Total"/> items are ticked.</summary>
public readonly record struct ChecklistProgress(int Done, int Total)
{
    /// <summary>A Checklist with items, all of them ticked. One without items is not complete.</summary>
    public bool Complete => Total > 0 && Done == Total;

    /// <param name="ticked">For each item of the Checklist, whether it is ticked.</param>
    public static ChecklistProgress Of(IEnumerable<bool> ticked)
    {
        var items = ticked.ToList();
        return new(items.Count(done => done), items.Count);
    }

    /// <summary>As shown on the Card and in the card dialog.</summary>
    public override string ToString() => $"{Done} of {Total}";
}

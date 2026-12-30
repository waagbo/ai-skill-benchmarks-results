namespace TaskBoard.Rules;

/// <summary>A Checklist's progress: the number of its items ticked out of the total.</summary>
public readonly record struct ChecklistProgress(int Ticked, int Total)
{
    /// <summary>The progress of a Checklist, given for each item whether it is ticked.</summary>
    public static ChecklistProgress Of(IEnumerable<bool> items)
    {
        var ticked = items.ToList();
        return new(ticked.Count(isTicked => isTicked), ticked.Count);
    }

    /// <summary>A Card with no items shows no progress.</summary>
    public bool HasItems => Total > 0;

    /// <summary>All items ticked. A Checklist without items is not complete.</summary>
    public bool IsComplete => HasItems && Ticked == Total;

    /// <summary>As the User reads it.</summary>
    public override string ToString() => $"{Ticked} of {Total}";
}

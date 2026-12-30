namespace TaskBoard.Rules;

/// <summary>How many of a card's checklist items are ticked.</summary>
public readonly record struct ChecklistProgress(int Done, int Total)
{
    public static ChecklistProgress Of(IReadOnlyCollection<bool> ticked) => new(ticked.Count(t => t), ticked.Count);

    /// <summary>A card without items shows no progress at all.</summary>
    public bool HasItems => Total > 0;

    public bool IsComplete => HasItems && Done == Total;

    public string Text => $"{Done} of {Total}";
}

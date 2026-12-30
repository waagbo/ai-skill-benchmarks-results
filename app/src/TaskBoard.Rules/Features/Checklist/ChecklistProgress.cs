namespace TaskBoard.Rules.Checklist;

/// <summary>How far a Checklist has come.</summary>
public readonly record struct ChecklistProgress(int Done, int Total)
{
    public bool IsComplete => Total > 0 && Done == Total;

    public override string ToString() => $"{Done} of {Total}";
}

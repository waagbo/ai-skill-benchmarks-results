namespace TaskBoard.Client.Components;

/// <summary>A checklist item being edited. An empty id marks a new item.</summary>
public sealed class ChecklistRow(Guid id, string? text, bool done)
{
    public Guid Id { get; } = id;

    public string? Text { get; set; } = text;

    public bool Done { get; set; } = done;

    /// <summary>Stable identity on screen, also for new items.</summary>
    public object Key { get; } = new();

    public bool IsNew { get; init; }
}

namespace TaskBoard.Web.Features.Checklists;

/// <summary>One step on a Card's Checklist. The one thing that is really erased when it is removed.</summary>
public sealed class ChecklistItem
{
    public Guid Id { get; set; }

    public Guid CardId { get; set; }

    public required string Text { get; set; }

    public bool Ticked { get; set; }

    /// <summary>Where the item stands on its Checklist: the lower, the higher up.</summary>
    public int Position { get; set; }
}

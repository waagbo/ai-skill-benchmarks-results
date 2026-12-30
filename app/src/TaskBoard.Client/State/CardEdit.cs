using TaskBoard.Contracts;

namespace TaskBoard.Client.State;

/// <summary>The dialog's copy of a card. Nothing reaches the server until Save.</summary>
public sealed class CardEdit(CardDetail card)
{
    /// <summary>The version of the card as it was when the dialog opened.</summary>
    public int Version => card.Version;

    public string Title { get; set; } = card.Title;

    public string Description { get; set; } = card.Description;

    public Guid ListId { get; set; } = card.ListId;

    public DateOnly? DueDate { get; set; } = card.DueDate;

    public List<ChecklistEdit> Checklist { get; } =
        [.. card.Checklist.Select(i => new ChecklistEdit { Id = i.Id, Text = i.Text, Done = i.Done })];

    /// <summary>In the order they were added.</summary>
    public List<Guid> LabelIds { get; } = [.. card.LabelIds];

    public void SetLabel(Guid id, bool on) => Set(LabelIds, id, on);

    /// <summary>In the order they were added.</summary>
    public List<Guid> AssigneeIds { get; } = [.. card.AssigneeIds];

    public void SetAssignee(Guid id, bool on) => Set(AssigneeIds, id, on);

    private static void Set(List<Guid> ids, Guid id, bool on)
    {
        if (!on)
        {
            ids.Remove(id);
        }
        else if (!ids.Contains(id))
        {
            ids.Add(id);
        }
    }

    public int ItemsDone => Checklist.Count(i => i.Done);

    public void AddItem(string text) => Checklist.Add(new ChecklistEdit { Text = text });

    public SaveCardRequest ToRequest() => new(
        card.Version, Title, Description, ListId, DueDate,
        [.. Checklist.Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))],
        [.. LabelIds], [.. AssigneeIds]);
}

public sealed class ChecklistEdit
{
    public Guid? Id { get; init; }

    public string Text { get; set; } = "";

    public bool Done { get; set; }
}

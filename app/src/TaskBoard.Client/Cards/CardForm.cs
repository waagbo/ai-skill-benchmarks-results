using TaskBoard.Shared;

namespace TaskBoard.Client.Cards;

public sealed class ChecklistRow
{
    public ChecklistRow(string text) => Text = text;

    public ChecklistRow(ChecklistItemDto item) => (Id, Text, IsDone) = (item.Id, item.Text, item.IsDone);

    public Guid? Id { get; }

    /// <summary>Tells rows apart on screen, new ones included.</summary>
    public Guid Key { get; } = Guid.NewGuid();

    public string Text { get; set; }

    public bool IsDone { get; set; }
}

/// <summary>What the dialog is editing. Nothing here reaches the server before Save.</summary>
internal sealed class CardForm(CardDto card)
{
    /// <summary>The version the person is looking at.</summary>
    public int Version { get; } = card.Version;

    public string Title { get; set; } = card.Title;

    public string Description { get; set; } = card.Description;

    public DateOnly? DueDate { get; set; } = card.DueDate;

    public Guid ListId { get; set; } = card.ListId;

    public List<ChecklistRow> Checklist { get; } = card.Checklist.Select(i => new ChecklistRow(i)).ToList();

    public List<Guid> LabelIds { get; } = [.. card.LabelIds];

    public List<Guid> AssigneeIds { get; } = [.. card.AssigneeIds];

    public UpdateCardRequest ToRequest() => new(
        Version, Title, Description ?? "", DueDate, ListId,
        Checklist.Where(row => !string.IsNullOrWhiteSpace(row.Text))
            .Select(row => new ChecklistItemInput(row.Id, row.Text, row.IsDone))
            .ToArray(),
        LabelIds.ToArray(),
        AssigneeIds.ToArray());
}

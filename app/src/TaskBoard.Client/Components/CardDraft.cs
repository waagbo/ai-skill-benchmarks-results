using TaskBoard.Shared;

namespace TaskBoard.Client.Components;

/// <summary>The card dialog's copy of a card, which the user edits and then saves as a whole.</summary>
internal sealed class CardDraft(CardDetails card)
{
    public string Title { get; set; } = card.Title;

    public string Description { get; set; } = card.Description;

    public Guid ListId { get; set; } = card.ListId;

    public DateOnly? DueDate { get; set; } = card.DueDate;

    /// <summary>In the order on the card.</summary>
    public List<Guid> LabelIds { get; } = [.. card.LabelIds];

    public HashSet<Guid> AssigneeIds { get; } = [.. card.AssigneeIds];

    public List<Item> Checklist { get; } =
        [.. card.Checklist.Select(i => new Item { Id = i.Id, Text = i.Text, IsDone = i.IsDone })];

    public bool DiffersFromCard =>
        Title != card.Title
        || Description != card.Description
        || ListId != card.ListId
        || DueDate != card.DueDate
        || !LabelIds.SequenceEqual(card.LabelIds)
        || !AssigneeIds.SetEquals(card.AssigneeIds)
        || !Checklist.Select(i => (i.Id, i.Text, i.IsDone))
            .SequenceEqual(card.Checklist.Select(i => ((Guid?)i.Id, i.Text, i.IsDone)));

    public SaveCardRequest ToRequest() => new(
        card.Version,
        Title.Trim(),
        Description,
        ListId,
        DueDate,
        LabelIds,
        [.. AssigneeIds],
        [.. Checklist.Select(i => new ChecklistItemEdit(i.Id, i.Text.Trim(), i.IsDone))]);

    public sealed class Item
    {
        /// <summary>Identifies the item on the page, as a new item has no ID yet.</summary>
        public string Key { get; } = $"item-{Guid.NewGuid():N}";

        /// <summary>Null for a new item.</summary>
        public Guid? Id { get; init; }

        public string Text { get; set; } = "";

        public bool IsDone { get; set; }
    }
}

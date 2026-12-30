using TaskBoard.Shared;

namespace TaskBoard.Client.Boards;

/// <summary>The card as it is being edited in the dialog. Nothing of it is stored before Save.</summary>
public sealed class CardDraft(CardDto card)
{
    public string Title { get; set; } = card.Title;
    public string Description { get; set; } = card.Description;
    public DateOnly? DueDate { get; set; } = card.DueDate;
    public Guid ListId { get; set; } = card.ListId;
    public List<Guid> LabelIds { get; } = [.. card.LabelIds];
    public List<Guid> AssigneeIds { get; } = [.. card.AssigneeIds];
    public List<Item> Checklist { get; } = [.. card.Checklist.Select(i => new Item { Id = i.Id, Text = i.Text, Done = i.Done })];

    /// <summary>
    /// The card as it is sent. Someone removed from the board meanwhile is left out: the dialog lists only members, so
    /// there would be no way to take them off.
    /// </summary>
    public SaveCardRequest ToRequest(IEnumerable<MemberDto> members) => new(
        card.Version,
        ListId,
        Title,
        Description,
        DueDate,
        [.. LabelIds],
        [.. AssigneeIds.Where(id => members.Any(m => m.Id == id))],
        [.. Checklist.Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))]);

    public sealed class Item
    {
        public Guid? Id { get; init; }

        /// <summary>Tells the items of the dialog apart, also those that the server does not know yet.</summary>
        public Guid Key { get; } = Guid.NewGuid();
        public required string Text { get; set; }
        public bool Done { get; set; }
    }
}

using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;

namespace TaskBoard.Client.Features.Cards;

/// <summary>The Checklist as being edited in the Card dialog.</summary>
public sealed class ChecklistDraft
{
    public List<Item> Items { get; } = [];

    public static ChecklistDraft From(IEnumerable<ChecklistItemDto> items)
    {
        var draft = new ChecklistDraft();
        draft.Items.AddRange(items.Select(i => new Item { Id = i.Id, Text = i.Text, IsDone = i.IsDone }));
        return draft;
    }

    /// <summary>A new item that was never given a text is not part of the Checklist.</summary>
    private IEnumerable<Item> Kept => Items.Where(i => i.Id is not null || !string.IsNullOrWhiteSpace(i.Text));

    public ChecklistProgress Progress => ChecklistProgress.Of(Kept.Select(i => i.IsDone));

    /// <summary>Whether every item has the text it needs to be saved.</summary>
    public bool IsValid => Kept.All(i => Names.TryNormalize(i.Text, Limits.ChecklistItemText, out _));

    public IReadOnlyList<SaveChecklistItem> ToRequest() => [.. Kept.Select(i => new SaveChecklistItem(i.Id, i.Text, i.IsDone))];

    public sealed class Item
    {
        /// <summary>Null until the item has been saved.</summary>
        public Guid? Id { get; init; }

        public string Text { get; set; } = "";
        public bool IsDone { get; set; }
    }
}

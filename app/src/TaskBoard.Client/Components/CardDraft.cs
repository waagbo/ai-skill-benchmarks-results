using TaskBoard.Shared;

namespace TaskBoard.Client.Components;

/// <summary>What the card dialog holds: nothing of it is stored until Save.</summary>
public sealed class CardDraft(CardDetailDto card)
{
    public string Title { get; set; } = card.Title;
    public string Description { get; set; } = card.Description;
    public DateOnly? Due { get; set; } = card.Due;
    public Guid ListId { get; set; } = card.ListId;
    public List<Guid> LabelIds { get; } = [.. card.LabelIds];
    public List<Guid> AssigneeIds { get; } = [.. card.AssigneeIds];
    public List<Item> Checklist { get; } = [.. card.Checklist.Select(i => new Item(i.Id, i.Text, i.Done))];

    /// <summary>A checklist item that is typed and not yet added.</summary>
    public string NewItem { get; set; } = "";

    /// <summary>How many typed items have gone onto the checklist.</summary>
    public int ItemsAdded { get; private set; }

    /// <summary>A label name that is typed and not yet created.</summary>
    public string NewLabel { get; set; } = "";

    /// <summary>A label's new name is typed and not yet saved.</summary>
    public bool Renaming { get; set; }

    public bool HasChanges =>
        Title != card.Title
        || Description != card.Description
        || Due != card.Due
        || ListId != card.ListId
        || NewItem.Trim().Length > 0
        || NewLabel.Trim().Length > 0
        || Renaming
        || !LabelIds.SequenceEqual(card.LabelIds)
        || !AssigneeIds.ToHashSet().SetEquals(card.AssigneeIds)
        || !Items().SequenceEqual(card.Checklist);

    private IEnumerable<ChecklistItemDto> Items() =>
        Checklist.Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done));

    /// <summary>
    /// Takes off whoever was chosen here and has since left the board: the server would refuse the save, and the
    /// dialog no longer shows them to take off. Who was on the card when it opened stays stored on it.
    /// </summary>
    public void DropLeavers(IReadOnlyList<MemberDto> members) =>
        AssigneeIds.RemoveAll(id => !card.AssigneeIds.Contains(id) && members.All(m => m.Id != id));

    /// <summary>What stands in the way of a save, or null.</summary>
    public string? Problem() =>
        TextRules.CheckCardTitle(Title)
        ?? TextRules.CheckDescription(Description)
        ?? Checklist.Select(i => TextRules.CheckChecklistItem(i.Text)).FirstOrDefault(problem => problem is not null)
        ?? (NewItem.Trim().Length > 0 ? TextRules.CheckChecklistItem(NewItem) : null)
        ?? (NewLabel.Trim().Length > 0 ? "Create the new label or clear its name before you save." : null)
        ?? (Renaming ? "Rename the label or cancel the rename before you save." : null);

    /// <summary>Adds the typed item to the list, if it can be one.</summary>
    public string? AddNewItem()
    {
        if (TextRules.CheckChecklistItem(NewItem) is { } problem)
        {
            return problem;
        }

        Checklist.Add(new Item(null, NewItem.Trim(), false));
        NewItem = "";
        ItemsAdded++;
        return null;
    }

    public SaveCardRequest ToRequest()
    {
        // Typed and not yet added is still what the user wants on the card.
        if (NewItem.Trim().Length > 0)
        {
            AddNewItem();
        }

        return new(Title, Description, Due, ListId, LabelIds, AssigneeIds, [.. Items()], card.Version);
    }

    public sealed class Item(Guid? id, string text, bool done)
    {
        public Guid? Id { get; } = id;
        public Guid Key { get; } = Guid.NewGuid();
        public string Text { get; set; } = text;
        public bool Done { get; set; } = done;
    }
}

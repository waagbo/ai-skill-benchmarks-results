using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

/// <summary>What the card dialog is editing. Nothing reaches the server before Save.</summary>
public sealed class CardDraft
{
    public CardDraft(CardDto card, ListDto list)
    {
        Original = card;
        Title = card.Title;
        Description = card.Description;
        DueDate = card.DueDate;
        ListId = OriginalListId = list.Id;
        _position = OriginalPosition = list.Cards.Select(c => c.Id).ToList().IndexOf(card.Id) + 1;
        LabelIds = [.. card.LabelIds];
        AssigneeIds = [.. card.AssigneeIds];
        Checklist = [.. card.Checklist.Select(i => new DraftItem { Id = i.Id, Text = i.Text, Done = i.Done })];
    }

    public List<Guid> LabelIds { get; }
    public List<Guid> AssigneeIds { get; }
    public List<DraftItem> Checklist { get; }

    /// <summary>Text typed for a new item but not yet added; Save includes it.</summary>
    public string? PendingItem { get; set; }

    public void AddPendingItem()
    {
        if (!string.IsNullOrWhiteSpace(PendingItem))
            Checklist.Add(new DraftItem { Text = PendingItem.Trim() });
        PendingItem = null;
    }

    public CardDto Original { get; }
    private Guid OriginalListId { get; }
    private int OriginalPosition { get; }

    public string Title { get; set; }
    public string Description { get; set; }
    public DateOnly? DueDate { get; set; }
    public Guid ListId { get; private set; }
    private int _position;
    private bool _positionChosen;

    /// <summary>What the dialog shows. Only a number the user picks is sent.</summary>
    public int Position
    {
        get => _position;
        set
        {
            if (value < 1 || value == _position)
                return;

            (_position, _positionChosen) = (value, true);
        }
    }

    /// <summary>Another list means its bottom, until a position is chosen.</summary>
    public void ChooseList(ListDto list)
    {
        ListId = list.Id;
        _position = ListId == OriginalListId ? OriginalPosition : list.Cards.Count + 1;
        _positionChosen = false;
    }

    /// <summary>How many places there are to choose from in the chosen list.</summary>
    public int Places(ListDto chosen) => chosen.Id == OriginalListId ? chosen.Cards.Count : chosen.Cards.Count + 1;

    public SaveCardRequest ToRequest()
    {
        var chosen = _positionChosen && !(ListId == OriginalListId && Position == OriginalPosition);
        AddPendingItem();
        return new(
            Original.Version, Title, Description, DueDate, ListId, chosen ? Position : null, LabelIds, AssigneeIds,
            [.. Checklist.Select(i => new SaveChecklistItem(i.Id, i.Text, i.Done))]);
    }
}

public sealed class DraftItem
{
    public Guid? Id { get; init; }
    public string Text { get; set; } = "";
    public bool Done { get; set; }
}

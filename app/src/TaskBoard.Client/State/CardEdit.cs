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

    /// <summary>Whether anything here differs from the card as it was opened.</summary>
    public bool HasChanges =>
        Title != card.Title || Description != card.Description || ListId != card.ListId || DueDate != card.DueDate
        || !Checklist.Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done)).SequenceEqual(card.Checklist)
        || !LabelIds.SequenceEqual(card.LabelIds) || !AssigneeIds.SequenceEqual(card.AssigneeIds);

    /// <summary>The text typed here that the card does not have: what would be lost with the form.</summary>
    public TypedText[] Typed()
    {
        TypedText[] typed =
        [
            new("Title", Title == card.Title ? "" : Title),
            new("Description", Description == card.Description ? "" : Description),
            .. Checklist
                .Where(item => item.Text != card.Checklist.FirstOrDefault(i => i.Id == item.Id)?.Text)
                .Select(item => new TypedText("Checklist item", item.Text)),
        ];
        return [.. typed.Where(t => !string.IsNullOrWhiteSpace(t.Text))];
    }

    // An input is keyed by its field's round: a focused one keeps showing its old text when the value changes.
    public int TitleRound { get; private set; }

    public int DescriptionRound { get; private set; }

    public int ListRound { get; private set; }

    public int DueRound { get; private set; }

    /// <summary>The copy of a newer version of the card, replacing what <paramref name="shown"/> holds.</summary>
    public static CardEdit Following(CardEdit shown, CardDetail card)
    {
        var edit = new CardEdit(card)
        {
            TitleRound = shown.TitleRound + (shown.Title == card.Title ? 0 : 1),
            DescriptionRound = shown.DescriptionRound + (shown.Description == card.Description ? 0 : 1),
            ListRound = shown.ListRound + (shown.ListId == card.ListId ? 0 : 1),
            DueRound = shown.DueRound + (shown.DueDate == card.DueDate ? 0 : 1),
        };
        foreach (var item in edit.Checklist)
        {
            if (shown.Checklist.Find(i => i.Id == item.Id) is { } before)
            {
                item.Round = before.Round + (before.Text == item.Text ? 0 : 1);
            }
        }

        return edit;
    }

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

    /// <summary>Moves when the text is replaced by someone else's.</summary>
    public int Round { get; set; }
}

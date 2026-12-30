using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Client.Services;

/// <summary>The open form for a label of the board: a new one, or a new name for one.</summary>
/// <param name="Initial">What the name field held when the form opened.</param>
public abstract record LabelEntry(string Initial, string Name)
{
    /// <summary>Why it was not accepted when it was last sent.</summary>
    public string? Problem { get; init; }

    /// <summary>Something is typed that has not been sent.</summary>
    public bool IsUnsent => Name.Trim() != Initial;
}

public sealed record NewLabelEntry(string Name, LabelColor Color) : LabelEntry(string.Empty, Name);

public sealed record RenameLabelEntry(Guid LabelId, string Initial, string Name) : LabelEntry(Initial, Name);

/// <summary>What the card dialog holds: the card as it was read, and what has been typed or chosen since.</summary>
public sealed class CardDraft(CardDetails read)
{
    private CardContent _read = read.Content.Stored();

    // Every label that has been on the card since it was opened, in order, and whether it is on it now: one
    // that is taken off and put back keeps its place, and the card counts as unchanged.
    private readonly OrderedDictionary<Guid, bool> _labels =
        new((read.Content.LabelIds ?? []).Select(id => KeyValuePair.Create(id, true)));

    private readonly List<ChecklistItemContent> _items = [.. read.Content.Checklist ?? []];
    private readonly HashSet<Guid> _assignees = [.. read.Content.AssigneeIds ?? []];
    private Guid _newItemId = Guid.CreateVersion7();

    /// <summary>Raised after every edit, so that what follows from one, such as <see cref="IsUnsaved"/>, is read again.</summary>
    public event Action? Edited;

    /// <summary>The version that was read. A save sends it, and is refused when the card has moved on.</summary>
    public int Version { get; } = read.Version;

    public ListChoice[] Lists { get; private set; } = read.Lists;

    public LabelSummary[] BoardLabels { get; private set; } = read.Labels;

    public UserSummary[] Members { get; private set; } = read.Members;

    public Guid ListId { get; set => Set(ref field, value); } = read.Content.ListId;

    public string? Title { get; set => Set(ref field, value); } = read.Content.Title;

    public string? Description { get; set => Set(ref field, value); } = read.Content.Description;

    public DateOnly? DueDate { get; set => Set(ref field, value); } = read.Content.DueDate;

    /// <summary>The text in the field for a new checklist item, or null while there is no field.</summary>
    public string? NewItemText { get; set => Set(ref field, value); }

    /// <summary>The open form for a label, or null. Sending it is apart from the card's save.</summary>
    public LabelEntry? LabelEntry { get; set => Set(ref field, value); }

    /// <summary>The labels on the card, in their order.</summary>
    public IEnumerable<LabelSummary> Labels =>
        LabelIds.SelectMany(id => BoardLabels.Where(label => label.Id == id));

    public IReadOnlyList<ChecklistItemContent> Items => _items;

    /// <summary>In the order of the members.</summary>
    public IEnumerable<UserSummary> Assignees => Members.Where(member => _assignees.Contains(member.UserId));

    /// <summary>What a save sends. Text left in the field for a new item is an item too, so that it is not lost.</summary>
    public CardContent Content => new(
        ListId, Title, Description, DueDate,
        [.. LabelIds],
        string.IsNullOrWhiteSpace(NewItemText) ? [.. _items] : [.. _items, new(_newItemId, NewItemText, Done: false)],
        [.. _assignees]);

    /// <summary>A save would change the card.</summary>
    public bool IsChanged => Content.Stored() != _read;

    /// <summary>Something would be lost if the dialog closed now.</summary>
    public bool IsUnsaved => IsChanged || LabelEntry is { IsUnsent: true };

    public bool HasLabel(Guid labelId) => _labels.GetValueOrDefault(labelId);

    public void SetLabel(Guid labelId, bool on)
    {
        if (on || _labels.ContainsKey(labelId))
        {
            _labels[labelId] = on;
        }

        Edited?.Invoke();
    }

    public bool IsAssigned(Guid userId) => _assignees.Contains(userId);

    public void SetAssigned(Guid userId, bool assigned)
    {
        _ = assigned ? _assignees.Add(userId) : _assignees.Remove(userId);
        Edited?.Invoke();
    }

    /// <summary>Makes the text in the field for a new item an item, and empties the field.</summary>
    public void AddNewItem()
    {
        _items.Add(new(_newItemId, NewItemText!.Trim(), Done: false));
        _newItemId = Guid.CreateVersion7();
        NewItemText = "";
    }

    public void SetDone(Guid itemId, bool done) => ChangeItem(itemId, item => item with { Done = done });

    public void SetText(Guid itemId, string text) => ChangeItem(itemId, item => item with { Text = text });

    public void RemoveItem(Guid itemId)
    {
        _items.RemoveAll(item => item.Id == itemId);
        Edited?.Invoke();
    }

    /// <summary>Takes what can be chosen as it is now. What was typed stays, and so does the version.</summary>
    public void Offer(CardDetails now)
    {
        Lists = now.Lists;
        if (!Lists.Any(list => list.Id == ListId))
        {
            ListId = now.Content.ListId;
        }

        BoardLabels = now.Labels;
        OfferMembers(now);
        Edited?.Invoke();
    }

    // What was read follows what is offered as what shows does, so that neither is an edit.
    private void OfferMembers(CardDetails now)
    {
        Guid[] offered = [.. Members.Select(member => member.UserId)];
        Members = now.Members;
        var members = Members.Select(member => member.UserId).ToHashSet();
        var assigned = now.Content.AssigneeIds ?? [];

        var shown = Assignment.Reoffered(_assignees, offered, members, assigned);
        _assignees.Clear();
        _assignees.UnionWith(shown);
        _read = _read with { AssigneeIds = Assignment.Reoffered(_read.AssigneeIds ?? [], offered, members, assigned) };
    }

    private IEnumerable<Guid> LabelIds => _labels.Where(label => label.Value).Select(label => label.Key);

    private void ChangeItem(Guid itemId, Func<ChecklistItemContent, ChecklistItemContent> change)
    {
        var index = _items.FindIndex(item => item.Id == itemId);
        if (index >= 0)
        {
            _items[index] = change(_items[index]);
            Edited?.Invoke();
        }
    }

    private void Set<T>(ref T stored, T value)
    {
        stored = value;
        Edited?.Invoke();
    }
}

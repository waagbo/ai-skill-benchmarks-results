using TaskBoard.Contracts.Boards;

namespace TaskBoard.Client.Features.Cards;

/// <summary>
/// The Card as being edited in the Card dialog. Nothing reaches the server until Save. Each field component
/// of the dialog edits its own property here.
/// </summary>
public sealed class CardDraft
{
    private int _version;

    public Guid ListId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public HashSet<Guid> LabelIds { get; private init; } = [];
    public ChecklistDraft Checklist { get; private init; } = new();
    public HashSet<string> AssigneeIds { get; private init; } = [];

    public static CardDraft From(ListDto list, CardDto card) => new()
    {
        _version = card.Version,
        ListId = list.Id,
        Title = card.Title,
        Description = card.Description,
        DueDate = card.DueDate,
        LabelIds = [.. card.LabelIds],
        Checklist = ChecklistDraft.From(card.Checklist),
        AssigneeIds = [.. card.AssigneeIds],
    };

    public SaveCardRequest ToRequest() => new()
    {
        Version = _version,
        ListId = ListId,
        Title = Title,
        Description = Description,
        DueDate = DueDate,
        LabelIds = [.. LabelIds],
        Checklist = Checklist.ToRequest(),
        AssigneeIds = [.. AssigneeIds],
    };
}

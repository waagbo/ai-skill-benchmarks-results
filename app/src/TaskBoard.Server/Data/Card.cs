using TaskBoard.Shared.Api;

namespace TaskBoard.Server.Data;

public sealed class Card : IPositioned
{
    public Guid Id { get; set; }

    public Guid ListId { get; set; }

    public required string Title { get; set; }

    public string Description { get; set; } = "";

    public DateOnly? DueDate { get; set; }

    /// <summary>The order in the list, lowest first.</summary>
    public int Position { get; set; }

    /// <summary>What a save or drag must still match to be accepted.</summary>
    public int Version { get; set; } = 1;

    /// <summary>When the card was removed, or null (ADR 0002).</summary>
    public DateTimeOffset? ArchivedAt { get; set; }

    public List<CardLabel> Labels { get; } = [];

    public List<ChecklistItem> Checklist { get; } = [];

    public List<CardAssignee> Assignees { get; } = [];

    /// <summary>
    /// What the card's dialog can change, in the form of <see cref="CardContent.Stored"/>. The labels, the
    /// checklist and the assignees must be loaded. Whoever is assigned and no longer a member is not in it.
    /// </summary>
    public CardContent Content(IReadOnlySet<Guid> members) => new(
        ListId, Title, Description, DueDate,
        [.. Labels.OrderBy(label => label.Position).ThenBy(label => label.LabelId).Select(label => label.LabelId)],
        [
            .. Checklist
                .Where(item => item.ArchivedAt is null)
                .OrderBy(item => item.Position).ThenBy(item => item.Id)
                .Select(item => new ChecklistItemContent(item.Id, item.Text, item.Done)),
        ],
        [.. Assignees.Select(assignee => assignee.UserId).Where(members.Contains).Order()]);
}

/// <summary>A label put on a card.</summary>
public sealed class CardLabel
{
    public Guid CardId { get; set; }

    public Guid LabelId { get; set; }

    /// <summary>The order of the labels on the card.</summary>
    public int Position { get; set; }

    public Label Label { get; set; } = null!;
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; }

    public Guid CardId { get; set; }

    public required string Text { get; set; }

    public bool Done { get; set; }

    public int Position { get; set; }

    /// <summary>When the item was removed, or null (ADR 0002).</summary>
    public DateTimeOffset? ArchivedAt { get; set; }
}

/// <summary>
/// A user named on a card. It belongs to the user, not to a membership: it is kept when the member is
/// removed, and whoever reads it shows it only while the user is a member.
/// </summary>
public sealed class CardAssignee
{
    public Guid CardId { get; set; }

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;
}

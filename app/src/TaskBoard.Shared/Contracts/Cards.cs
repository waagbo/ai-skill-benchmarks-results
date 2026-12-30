namespace TaskBoard.Shared.Contracts;

public sealed record AddCardRequest(string Title)
{
    public const int TitleMaxLength = 200;
}

/// <summary>
/// Everything the card dialog holds, saved as one change; the dialog edits one of these. A new field of the dialog is
/// one more property here and one more line in <see cref="From"/>. Make it <c>required</c>, so that a request that
/// leaves it out is refused rather than clearing it. Then see <c>CardDialogRule.AsTyped</c>.
/// </summary>
public sealed record SaveCardRequest
{
    public const int DescriptionMaxLength = 10_000;

    /// <summary>The Card's version when the dialog opened.</summary>
    public required int Version { get; init; }

    /// <summary>Held to the same rules as <see cref="AddCardRequest"/>'s.</summary>
    public required string Title { get; set; }

    public required string Description { get; set; }

    /// <summary>A Card that changes List goes to the bottom of the new one.</summary>
    public required Guid ListId { get; set; }

    /// <summary>Null clears it.</summary>
    public required DateOnly? DueDate { get; set; }

    /// <summary>
    /// All the items the Checklist is to have. One that the Card has and this leaves out is removed; new ones go to
    /// the end.
    /// </summary>
    public required List<ChecklistItemDraft> Checklist { get; set; }

    /// <summary>Labels of the Board, in the order they were put on the Card.</summary>
    public required IReadOnlyList<Guid> LabelIds { get; set; }

    /// <summary>The Users who are to be its Assignees, Members of the Board all.</summary>
    public required IReadOnlyList<Guid> AssigneeIds { get; set; }

    /// <summary>The Card as it is, ready to be changed and sent back.</summary>
    public static SaveCardRequest From(CardDto card) => new()
    {
        Version = card.Version,
        Title = card.Title,
        Description = card.Description,
        ListId = card.ListId,
        DueDate = card.DueDate,
        Checklist = [.. card.Checklist.Select(i => new ChecklistItemDraft { Id = i.Id, Text = i.Text, Done = i.Done })],
        LabelIds = [.. card.LabelIds],
        AssigneeIds = [.. card.AssigneeIds],
    };
}

/// <summary>A Card, both on the open Board and in the card dialog. What it holds is one property each.</summary>
public sealed record CardDto
{
    public required Guid Id { get; init; }

    public required Guid ListId { get; init; }

    public required string Title { get; init; }

    public required string Description { get; init; }

    /// <summary>A calendar day, without a time or time zone.</summary>
    public required DateOnly? DueDate { get; init; }

    /// <summary>The Checklist items, in their order.</summary>
    public required ValueList<ChecklistItemDto> Checklist { get; init; }

    /// <summary>In the order they were put on the Card. Their names and colours are on the Board.</summary>
    public required ValueList<Guid> LabelIds { get; init; }

    /// <summary>The Users who are its Assignees, in no order that means anything. Their names are on the Board.</summary>
    public required ValueList<Guid> AssigneeIds { get; init; }

    /// <summary>How many Comments it has. The Comments themselves are read for the card dialog only.</summary>
    public required int CommentCount { get; init; }

    /// <summary>Goes up with every change to the Card, but not when it only changes place within its List.</summary>
    public required int Version { get; init; }
}

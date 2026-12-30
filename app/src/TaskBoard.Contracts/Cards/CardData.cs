namespace TaskBoard.Contracts;

public sealed record AddCardRequest(Guid ListId, string Title);

/// <summary>
/// Where a dragged Card is to land: in this List, just before <paramref name="BeforeCardId"/>, or at the end if
/// that is null. Never a numeric place, so that it means the same on a filtered or meanwhile changed Board.
/// </summary>
public sealed record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

/// <summary>
/// A whole Card: what the Board page shows, what the dialog opens with (and edits as its draft) and what a save
/// sends back. Partial and mutable, so that a feature adds a property from its own folder and has it in all three;
/// the server fills and saves it with an <c>ICardPart</c>.
/// </summary>
public sealed partial record CardData
{
    public Guid Id { get; set; }

    public Guid ListId { get; set; }

    public string Title { get; set; } = "";

    public string Description { get; set; } = "";

    /// <summary>As read. A save is refused if the Card has changed since.</summary>
    public int Version { get; set; }
}

public sealed partial record BoardView
{
    /// <summary>The Cards of all Lists; those of one List come top to bottom.</summary>
    public IReadOnlyList<CardData> Cards { get; init; } = [];
}

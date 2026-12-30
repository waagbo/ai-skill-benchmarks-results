using TaskBoard.Web.Features.Lists;

namespace TaskBoard.Web.Features.Cards;

/// <summary>A Card is never erased. Its Board is the Board of its List.</summary>
public sealed partial class Card
{
    public Guid Id { get; set; }

    public Guid ListId { get; set; }

    /// <summary>For queries. Not loaded unless asked for.</summary>
    public BoardList List { get; set; } = null!;

    public required string Title { get; set; }

    public string Description { get; set; } = "";

    /// <summary>Where the Card stands in its List: the lower, the higher up.</summary>
    public int Position { get; set; }

    /// <summary>
    /// Rises whenever this Card itself changes, and not when others shift around it. Whoever changes a Card
    /// raises it, under the Board lock, so that an older open dialog can't save over the change.
    /// </summary>
    public int Version { get; set; } = 1;
}

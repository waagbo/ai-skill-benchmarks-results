using TaskBoard.Contracts.Cards;

namespace TaskBoard.Contracts.Cards
{
    // The partial types here are extended by one file per feature, in that feature's folder.

    /// <summary>What the Board shows of a Card.</summary>
    public sealed partial record CardSummary
    {
        public Guid Id { get; set; }

        public Guid ListId { get; set; }

        public string Title { get; set; } = "";

        public string Description { get; set; } = "";
    }

    /// <summary>What the card dialog edits: read when it opens, sent back whole on Save.</summary>
    public sealed partial record CardFields
    {
        public const int MaxTitleLength = 200;
        public const int MaxDescriptionLength = 10_000;

        public Guid ListId { get; set; }

        public string Title { get; set; } = "";

        public string Description { get; set; } = "";
    }

    public sealed record CardDetail(Guid Id, int Version, CardFields Fields);

    /// <param name="Version">The version that was read. An outdated one is refused with 409.</param>
    public sealed record SaveCardRequest(int Version, CardFields Fields);

    public sealed record CreateCardRequest(Guid ListId, string Title);

    /// <param name="TargetCardId">The Card to go directly next to; null for the bottom of the List.</param>
    /// <param name="Below">Whether to go directly below the target rather than above it.</param>
    public sealed record MoveCardRequest(Guid ListId, Guid? TargetCardId, bool Below = false);
}

namespace TaskBoard.Contracts.Boards
{
    public sealed partial record BoardDetail
    {
        /// <summary>The Cards on the Board (no Archived cards), those of one List in their order.</summary>
        public IReadOnlyList<CardSummary> Cards { get; set; } = [];
    }
}

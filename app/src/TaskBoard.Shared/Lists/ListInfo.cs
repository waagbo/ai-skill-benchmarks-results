using TaskBoard.Shared.Cards;

namespace TaskBoard.Shared.Lists;

public record ListInfo
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }

    /// <summary>In the order of the List.</summary>
    public required IReadOnlyList<CardSummary> Cards { get; init; }
}

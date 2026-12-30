using TaskBoard.Contracts.Cards;

namespace TaskBoard.Contracts.Lists;

/// <summary>A list on an open board, with its cards from top to bottom.</summary>
public sealed record ListDetails(Guid Id, string Name, CardSummary[] Cards);

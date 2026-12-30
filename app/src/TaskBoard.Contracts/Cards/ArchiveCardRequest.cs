namespace TaskBoard.Contracts.Cards;

/// <summary>
/// Takes a card off its board, as it is stored. <paramref name="Version"/> is the version that was opened: the
/// card is not archived if it has another by now.
/// </summary>
public sealed record ArchiveCardRequest(int Version);

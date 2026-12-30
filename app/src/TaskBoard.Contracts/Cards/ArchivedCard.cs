namespace TaskBoard.Contracts.Cards;

/// <summary>An archived card as it is listed: its title and the list it came from, which may be removed by now.</summary>
public sealed record ArchivedCard(Guid Id, string Title, string ListName);

using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

public static class CardRules
{
    /// <summary>A change that started from an older copy of the card is refused as a whole.</summary>
    public static bool IsStale(Card card, int startedFromVersion) =>
        card.ArchivedAt != null || card.Version != startedFromVersion;
}

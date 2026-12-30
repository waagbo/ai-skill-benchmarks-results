using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

public static class RestoreRules
{
    public static bool IsStale(Card card, int startedFromVersion) =>
        card.ArchivedAt == null || card.Version != startedFromVersion;

    /// <param name="activeLists">The board's lists that have not been removed, in order.</param>
    /// <returns>Where the card goes back to, or null when the board has no list.</returns>
    public static BoardList? Target(BoardList former, IReadOnlyList<BoardList> activeLists) =>
        former.RemovedAt == null ? former : activeLists.FirstOrDefault();
}

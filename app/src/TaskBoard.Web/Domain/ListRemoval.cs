namespace TaskBoard.Web.Domain;

public static class ListRemoval
{
    /// <summary>Why a list cannot be removed, or null if it can. Archived cards do not count.</summary>
    public static string? Refusal(int cardsLeft) =>
        cardsLeft == 0 ? null : "Move or archive the cards in this list first.";
}

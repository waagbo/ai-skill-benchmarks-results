namespace TaskBoard.Rules.Lists;

public static class ListRemoval
{
    /// <param name="cardsArchived">One entry for each Card of the List: whether it is archived.</param>
    public static bool IsAllowed(IEnumerable<bool> cardsArchived) => cardsArchived.All(archived => archived);
}

namespace TaskBoard.Rules;

public static class CardRestore
{
    /// <summary>
    /// The list at whose end a restored card goes: its former one, or the first one if that has been removed.
    /// Null if there is no list, so that the card cannot be restored. <paramref name="lists"/> are the lists on
    /// the board, from left to right.
    /// </summary>
    public static Guid? TargetList(IReadOnlyList<Guid> lists, Guid formerList) =>
        lists.Contains(formerList) ? formerList : lists.Count > 0 ? lists[0] : null;
}

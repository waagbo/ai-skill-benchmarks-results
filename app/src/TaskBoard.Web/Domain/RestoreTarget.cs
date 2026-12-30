namespace TaskBoard.Web.Domain;

public static class RestoreTarget
{
    public const string NoList = "Add a list first, then restore the card.";

    /// <summary>The list a restored card goes to, given the board's lists in order.</summary>
    public static Guid? Choose(Guid formerList, IReadOnlyList<Guid> lists) =>
        lists.Contains(formerList) ? formerList : lists.Count > 0 ? lists[0] : null;
}

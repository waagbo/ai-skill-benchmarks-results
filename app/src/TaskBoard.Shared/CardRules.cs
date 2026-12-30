namespace TaskBoard.Shared;

public enum CardChange { Allowed, Outdated, Archived, NotArchived }

public static class CardRules
{
    /// <summary>Whether a change that started from <paramref name="basedOnVersion"/> may be made.</summary>
    public static CardChange CheckChange(int currentVersion, int basedOnVersion, bool archived) =>
        archived ? CardChange.Archived
        : currentVersion != basedOnVersion ? CardChange.Outdated
        : CardChange.Allowed;

    public static CardChange CheckRestore(int currentVersion, int basedOnVersion, bool archived) =>
        !archived ? CardChange.NotArchived
        : currentVersion != basedOnVersion ? CardChange.Outdated
        : CardChange.Allowed;

    /// <returns>The list the card came from, or null when another one has to be chosen.</returns>
    public static Guid? RestoreTarget(Guid originalList, IEnumerable<Guid> lists) =>
        lists.Contains(originalList) ? originalList : null;
}

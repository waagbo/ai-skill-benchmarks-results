namespace TaskBoard.Shared;

public static class Restore
{
    /// <summary>
    /// The list a restored card goes to: the one it came from, or, if that has been removed, the chosen one.
    /// Null when the person still has to choose, or to add a list first.
    /// </summary>
    public static Guid? Target(Guid originalListId, IReadOnlyCollection<Guid> listsOnBoard, Guid? chosenListId) =>
        listsOnBoard.Contains(originalListId) ? originalListId
        : chosenListId is { } chosen && listsOnBoard.Contains(chosen) ? chosen
        : null;
}

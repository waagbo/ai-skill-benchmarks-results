namespace TaskBoard.Shared.Cards;

/// <summary>When a change to a Card is refused because someone else has changed it meanwhile.</summary>
public static class CardConflicts
{
    /// <param name="openedVersion">The version the Save carries, see <see cref="CardFields.Version"/>.</param>
    public static bool RefusesSave(int openedVersion, int currentVersion, bool archived) =>
        archived || openedVersion != currentVersion;

    /// <summary>
    /// A drag only depends on where the Card was seen, not on its version: edits leave the place of a Card alone.
    /// </summary>
    /// <returns>Why the drag is refused, or null.</returns>
    public static string? DragRefusal(MoveCardRequest drag, bool archived, Guid listId, string rank)
    {
        if (archived)
            return "The card has been archived since the board was loaded.";
        return listId == drag.FromListId && rank == drag.FromRank
            ? null
            : "The card has been moved since the board was loaded.";
    }
}

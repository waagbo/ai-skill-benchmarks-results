namespace TaskBoard.Rules.Cards;

/// <summary>
/// A Card's version counts the changes that make an open card dialog outdated: edits, moves to another List and
/// archiving. Reordering within a List and renaming a Label leave it alone.
/// </summary>
public static class CardVersion
{
    /// <summary>Whether a Save made from version <paramref name="read"/> must be refused.</summary>
    public static bool IsStale(int read, int current, bool archived) => archived || read != current;

    public static int AfterMove(int version, Guid fromList, Guid toList) => fromList == toList ? version : version + 1;
}

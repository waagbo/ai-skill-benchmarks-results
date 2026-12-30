namespace TaskBoard.Shared.Rules;

/// <summary>When "Remove" in a List's menu may take it off the Board.</summary>
public static class ListRemoval
{
    /// <summary>A List can be removed when it holds no Cards other than Archived cards.</summary>
    /// <param name="cards">How many Cards the List holds, not counting Archived cards.</param>
    public static bool CanRemove(int cards) => cards == 0;
}

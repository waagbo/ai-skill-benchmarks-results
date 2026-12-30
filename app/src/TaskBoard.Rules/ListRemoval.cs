namespace TaskBoard.Rules;

/// <summary>Whether a List can be removed from its Board.</summary>
public static class ListRemoval
{
    /// <summary>Why not, for the User.</summary>
    public const string Refusal = "This List has Cards. Move or remove them first.";

    /// <param name="cards">How many Cards the List has on the Board: Archived cards don't count.</param>
    public static bool IsAllowed(int cards) => cards == 0;
}

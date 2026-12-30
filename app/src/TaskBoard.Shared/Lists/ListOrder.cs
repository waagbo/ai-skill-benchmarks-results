using TaskBoard.Shared.Ordering;

namespace TaskBoard.Shared.Lists;

public enum ListDirection
{
    Left,
    Right,
}

public static class ListOrder
{
    /// <param name="ranks">The ranks of the Board's Lists, in order.</param>
    /// <param name="index">The List to move one place.</param>
    /// <returns>Its new rank, or null when there is no place to move to.</returns>
    public static string? RankAfterMove(IReadOnlyList<string> ranks, int index, ListDirection direction)
    {
        var step = direction == ListDirection.Left ? -1 : 1;
        var passed = index + step;
        if (passed < 0 || passed >= ranks.Count)
            return null;

        var beyond = passed + step;
        var other = beyond >= 0 && beyond < ranks.Count ? ranks[beyond] : null;
        return direction == ListDirection.Left
            ? Rank.Between(other, ranks[passed])
            : Rank.Between(ranks[passed], other);
    }
}

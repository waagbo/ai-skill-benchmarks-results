using TaskBoard.Shared.Ordering;

namespace TaskBoard.Shared.Cards;

/// <param name="Rank">The rank of the Card that is put in.</param>
/// <param name="Following">New ranks for the Cards directly behind it, which is normally none.</param>
public record Placement(string Rank, IReadOnlyList<string> Following);

/// <param name="Before">The Card the dragged one will be in front of, or null for the bottom.</param>
/// <param name="Behind">Whether that is behind the Card under the pointer rather than in front of it.</param>
public record Landing<T>(T? Before, bool Behind) where T : struct;

public static class CardPlacement
{
    /// <param name="ranks">The ranks of the other Cards of the List, in order.</param>
    /// <param name="index">How many of them are to be in front of the Card.</param>
    public static Placement At(IReadOnlyList<string> ranks, int index)
    {
        var front = index > 0 ? ranks[index - 1] : null;

        // Cards added at the same moment can share a rank. There is no room between them,
        // so those behind the new place have to move up.
        var tied = 0;
        while (front is not null && index + tied < ranks.Count && ranks[index + tied] == front)
            tied++;

        var behind = index + tied < ranks.Count ? ranks[index + tied] : null;
        var rank = Rank.Between(front, behind);

        var following = new string[tied];
        var previous = rank;
        for (var i = 0; i < tied; i++)
            previous = following[i] = Rank.Between(previous, behind);

        return new Placement(rank, following);
    }

    /// <summary>
    /// Where a dragged Card lands. Dragged down within its List it goes behind the Card under the
    /// pointer, otherwise in front of it, so that every place can be reached.
    /// </summary>
    /// <param name="cards">The Cards of the List under the pointer, in order.</param>
    /// <param name="over">The Card under the pointer, or null for the List itself, meaning its bottom.</param>
    /// <returns>Null when the Card would stay where it is.</returns>
    public static Landing<T>? Landing<T>(IReadOnlyList<T> cards, T dragged, T? over) where T : struct
    {
        var from = IndexOf(cards, dragged);
        if (over is not { } card)
            return from >= 0 && from == cards.Count - 1 ? null : new Landing<T>(null, false);

        var to = IndexOf(cards, card);
        if (to < 0 || to == from)
            return null;
        if (from < 0 || to < from)
            return new Landing<T>(card, false);
        return new Landing<T>(to + 1 < cards.Count ? cards[to + 1] : null, true);
    }

    private static int IndexOf<T>(IReadOnlyList<T> cards, T card) where T : struct
    {
        for (var i = 0; i < cards.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(cards[i], card))
                return i;
        }

        return -1;
    }
}

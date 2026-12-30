using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

/// <summary>Positions are kept as 0, 1, 2 … within a board (lists) or a list (cards).</summary>
internal static class Ordering
{
    public static void Renumber(IReadOnlyList<BoardList> lists)
    {
        for (var i = 0; i < lists.Count; i++)
        {
            lists[i].Position = i;
        }
    }

    public static void Renumber(IReadOnlyList<Card> cards)
    {
        for (var i = 0; i < cards.Count; i++)
        {
            cards[i].Position = i;
        }
    }
}

using TaskBoard.Contracts;

namespace TaskBoard.Client.State;

/// <summary>What is being dragged, or what it is over. No card id means a list's free space.</summary>
public sealed record DragItem(Guid ListId, Guid? CardId);

/// <summary>
/// Where a drop puts a card. Drag events name the card under the pointer, not the pointer's position,
/// so the direction decides: dragged downwards in its own list it lands after that card, else before.
/// </summary>
public static class DropPosition
{
    public static bool GoesAfter(IReadOnlyList<Guid> targetList, Guid moving, Guid over)
    {
        var list = targetList.ToList();
        var from = list.IndexOf(moving);
        return from >= 0 && from < list.IndexOf(over);
    }

    /// <summary>The card to put it before; null for the end of the list.</summary>
    public static Guid? Before(IReadOnlyList<Guid> targetList, Guid moving, Guid? over)
    {
        if (over is not { } card || !GoesAfter(targetList, moving, card))
        {
            return over;
        }

        var next = targetList.ToList().IndexOf(card) + 1;
        return next < targetList.Count ? targetList[next] : null;
    }

    /// <summary>The board as it will look once the server has made the move.</summary>
    public static BoardDetail Apply(BoardDetail board, Guid moving, Guid toList, Guid? before)
    {
        var card = board.Lists.SelectMany(l => l.Cards).Single(c => c.Id == moving);
        return board with
        {
            Lists = [.. board.Lists.Select(list =>
            {
                var cards = list.Cards.Where(c => c.Id != moving).ToList();
                if (list.Id == toList)
                {
                    var index = before is { } id ? cards.FindIndex(c => c.Id == id) : -1;
                    cards.Insert(index < 0 ? cards.Count : index, card);
                }

                return list with { Cards = [.. cards] };
            })],
        };
    }

    public static bool Changes(BoardDetail board, Guid moving, Guid toList, Guid? before)
    {
        var after = Apply(board, moving, toList, before);
        return !board.Lists.Zip(after.Lists).All(pair => pair.First.Cards.Select(c => c.Id).SequenceEqual(pair.Second.Cards.Select(c => c.Id)));
    }
}

namespace TaskBoard.Shared;

public sealed record ListNameRequest(string Name);

public sealed record AddCardRequest(string Title);

public sealed record CreatedDto(Guid Id);

/// <param name="Step">-1 for left, 1 for right.</param>
public sealed record ShiftListRequest(int Step);

public static class ListRules
{
    public static bool CanRemove(int cardCount) => cardCount == 0;

    public static List<Guid> Shift(IReadOnlyList<Guid> lists, Guid list, int step)
    {
        var order = lists.ToList();
        var from = order.IndexOf(list);
        var to = from + Math.Sign(step);
        if (from >= 0 && to >= 0 && to < order.Count)
        {
            (order[from], order[to]) = (order[to], order[from]);
        }

        return order;
    }
}

namespace TaskBoard.Rules;

/// <summary>Where things stand in an order, such as Cards in a List or Lists on a Board: ascending position.</summary>
public static class Positions
{
    /// <summary>The position that comes after all of <paramref name="positions"/>.</summary>
    public static int After(IEnumerable<int> positions) => positions.DefaultIfEmpty(-1).Max() + 1;
}

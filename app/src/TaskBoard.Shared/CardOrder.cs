namespace TaskBoard.Shared;

/// <summary>Where a dragged card lands. The server stores it, and the client shows it before the answer.</summary>
public static class CardOrder
{
    /// <summary>
    /// A card dropped on another card takes that card's place. One dropped below the last card goes to the bottom.
    /// </summary>
    /// <param name="list">The cards of the list dropped in, which holds the card when the drag stays in its list.</param>
    public static List<Guid> Drop(IReadOnlyList<Guid> list, Guid card, Guid? over)
    {
        var overIndex = list.ToList().FindIndex(id => id == over);
        var result = list.Where(id => id != card).ToList();
        result.Insert(overIndex < 0 ? result.Count : Math.Min(overIndex, result.Count), card);
        return result;
    }
}

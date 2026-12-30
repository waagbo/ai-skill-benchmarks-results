using TaskBoard.Shared.Rules;

namespace TaskBoard.Client.Services;

/// <summary>
/// What the board on the screen is narrowed by, and the card that the page tells about when the filter hides it.
/// </summary>
public sealed class FilterState
{
    public CardFilter Filter { get; private set; } = CardFilter.None;

    /// <summary>The card last added or opened since the filter last changed.</summary>
    public Guid? LastCardId { get; private set; }

    /// <summary>Changes the filter. A card used before the change is not told about any more.</summary>
    public void Narrow(CardFilter filter)
    {
        Filter = filter;
        LastCardId = null;
    }

    /// <summary>The user has added or opened the card.</summary>
    public void Used(Guid cardId) => LastCardId = cardId;

    public void Clear() => Narrow(CardFilter.None);
}

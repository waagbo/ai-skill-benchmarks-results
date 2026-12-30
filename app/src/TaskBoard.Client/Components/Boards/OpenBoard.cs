using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Client.Components.Boards;

/// <summary>
/// The Board on the Board page, cascaded to everything on it:
/// <c>[CascadingParameter] private OpenBoard Board { get; set; }</c>. One instance lasts as long as the page shows
/// that Board, so it can also hold what several components there share.
/// </summary>
public sealed class OpenBoard(BoardDto data, Func<Task> reload, Action redraw)
{
    /// <summary>The Board as last read from the server, or with a move that the server has yet to answer.</summary>
    public BoardDto Data { get; private set; } = data;

    private Guid? cardToFocus;

    /// <summary>Takes the Board as just read from the server. It does not redraw.</summary>
    public void Read(BoardDto read) => Data = read;

    /// <summary>What the Cards are filtered by. It is kept nowhere else, so it is gone after a reload.</summary>
    public CardFilter Filter { get; private set; } = new();

    /// <summary>The Cards the List shows, those the filter lets through, from top to bottom.</summary>
    public IReadOnlyList<CardDto> CardsIn(Guid listId) =>
    [
        .. Data.Cards.Where(card => card.ListId == listId && IsShown(card)),
    ];

    /// <summary>
    /// Gives a Card the keyboard's place on the page, wherever it now is. Nothing happens if it is not shown.
    /// </summary>
    public void Focus(Guid cardId)
    {
        cardToFocus = Data.Cards.Any(card => card.Id == cardId && IsShown(card)) ? cardId : null;
        redraw();
    }

    /// <summary>True once for the Card that is to take the focus, which its tile asks after each draw.</summary>
    public bool TakeFocus(Guid cardId)
    {
        if (cardToFocus != cardId)
            return false;

        cardToFocus = null;
        return true;
    }

    /// <summary>Sets the filter and redraws the page.</summary>
    public void FilterBy(CardFilter filter)
    {
        Filter = filter;
        redraw();
    }

    /// <summary>The Labels with these ids, in the same order. One the Board does not have (yet) is left out.</summary>
    public IEnumerable<LabelDto> LabelsOf(IEnumerable<Guid> ids) =>
        ids.Select(id => Data.Labels.FirstOrDefault(label => label.Id == id)).OfType<LabelDto>();

    /// <summary>The Members with these User ids, in the Board's order. Who it does not have (yet) is left out.</summary>
    public IEnumerable<MemberDto> MembersOf(IReadOnlyCollection<Guid> userIds) =>
        Data.Members.Where(member => userIds.Contains(member.UserId));

    /// <summary>
    /// Shows a Card where a move is to take it, without waiting for the server. Returns what takes that back, for when
    /// the server refuses, or null when the move would leave the Card where it is.
    /// </summary>
    public Action? MoveAhead(Guid cardId, MoveCardRequest move)
    {
        var before = Data;
        var cards = before.Cards.ToDictionary(card => card.Id);
        if (!cards.TryGetValue(cardId, out var card))
            return null;

        cards[cardId] = card with { ListId = move.ToListId };
        var order = CardPlacement.Place([.. before.Cards.Select(c => c.Id)], cardId, move.AboveCardId);
        var after = before with { Cards = [.. order.Select(id => cards[id])] };
        if (after.Cards.SequenceEqual(before.Cards))
            return null;

        Data = after;
        redraw();
        return () =>
        {
            if (Data != after)
                return; // Read anew meanwhile.
            Data = before;
            redraw();
        };
    }

    /// <summary>Call after a change on the server: reads the Board again and redraws the page.</summary>
    public Task ReloadAsync() => reload();

    private bool IsShown(CardDto card) => Filter.Matches(card.Title, card.Description, card.LabelIds);
}

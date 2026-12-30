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

    /// <summary>
    /// Whether the User may change the Board, by their role as last read. Whatever offers a change asks this each
    /// time it is drawn.
    /// </summary>
    public bool CanChange => BoardPermissions.CanChange(Data.Role);

    private Guid? cardToFocus;

    private readonly HashSet<(Guid ListId, object Field)> typedFor = [];

    public bool HasList(Guid listId) => PlaceOf(listId) is not null;

    /// <summary>The List's place on the Board, counted from the left, or null once it is removed.</summary>
    public int? PlaceOf(Guid listId)
    {
        for (var place = 0; place < Data.Lists.Count; place++)
        {
            if (Data.Lists[place].Id == listId)
                return place;
        }

        return null;
    }

    /// <summary>
    /// Says whether a field of a List holds typed text. While one does, the List stays on this page when someone
    /// removes it, so that the text is not lost.
    /// </summary>
    public void KeepList(Guid listId, object field, bool typed)
    {
        var changed = typed ? typedFor.Add((listId, field)) : typedFor.Remove((listId, field));
        if (changed && !HasList(listId))
            redraw();
    }

    /// <summary>Whether a removed List is still to be shown.</summary>
    public bool IsKept(Guid listId) => typedFor.Any(typed => typed.ListId == listId);

    /// <summary>Takes the Board as just read from the server. The page does the redrawing.</summary>
    public void Read(BoardDto read)
    {
        Data = read;
        Updated?.Invoke();
    }

    /// <summary>
    /// Raised when the Board has been read anew, after a change by anyone. For what the page's redrawing does not
    /// reach, such as a dialog; unsubscribe when disposed.
    /// </summary>
    public event Action? Updated;

    private readonly HashSet<object> holders = [];
    private TaskCompletionSource? released;

    /// <summary>Keeps the Board from being read anew until <see cref="Release"/> is given the same object.</summary>
    public void Hold(object holder)
    {
        holders.Add(holder);
        Holds++;
    }

    public void Release(object holder)
    {
        if (!holders.Remove(holder) || IsHeld)
            return;

        released?.SetResult();
        released = null;
    }

    public bool IsHeld => holders.Count > 0;

    /// <summary>How often the Board has been held: what was read across one of those times may be out of date.</summary>
    public int Holds { get; private set; }

    /// <summary>Returns once nothing holds the Board.</summary>
    public Task FreeAsync() => IsHeld
        ? (released ??= new(TaskCreationOptions.RunContinuationsAsynchronously)).Task
        : Task.CompletedTask;

    /// <summary>Set when the User deletes the Board here, so that its going is not news to this page.</summary>
    public bool IsLeft { get; private set; }

    public void Leave() => IsLeft = true;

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

    /// <summary>
    /// For a Card that may have been read after the Board: reads the Board again when the Card has a Label or an
    /// Assignee that the Board does not hold.
    /// </summary>
    public Task CatchUpAsync(IReadOnlyCollection<Guid> labelIds, IReadOnlyCollection<Guid> assigneeIds) =>
        LabelsOf(labelIds).Count() < labelIds.Count || MembersOf(assigneeIds).Count() < assigneeIds.Count
            ? ReloadAsync()
            : Task.CompletedTask;

    /// <summary>Call after a change on the server: reads the Board again and redraws the page.</summary>
    public Task ReloadAsync() => reload();

    private bool IsShown(CardDto card) => Filter.Matches(card.Title, card.Description, card.LabelIds);
}

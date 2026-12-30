using TaskBoard.Client.Auth;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Client.Components.Cards;

/// <summary>
/// What has been typed as a new Comment on each Card and not submitted, and what of it is on its way. It is kept in the
/// app's memory only, so until the page is reloaded, which signing out does too. Each User gets back their own only.
/// When the User can no longer get at its field, the text is also shown back to them (<see cref="KeptText"/>): they can
/// no longer write on the Board, or a removed List has taken the Card with it.
/// </summary>
public sealed class UnsentComments(SessionState session, KeptText kept)
{
    private sealed class Unsent(Guid boardId, Guid listId, string cardTitle, string text)
    {
        public Guid BoardId => boardId;

        /// <summary>The List that the Card was last seen in.</summary>
        public Guid ListId { get; set; } = listId;

        public string CardTitle => cardTitle;

        public string Text => text;

        public bool ShownBack { get; set; }
    }

    private readonly Dictionary<(Guid UserId, Guid CardId), Unsent> comments = [];
    private readonly Dictionary<(Guid UserId, Guid CardId), Task<string?>> sends = [];
    private Guid? openCard; // Its dialog is open, so its field is there, with the text in it.

    /// <summary>The signed-in User's text for this Card, empty when there is none.</summary>
    public string this[Guid cardId] => comments.GetValueOrDefault(Own(cardId))?.Text ?? "";

    /// <summary>Takes what is now typed for this Card. An empty text forgets it.</summary>
    public void Write(Guid boardId, CardDto card, string text)
    {
        var key = Own(card.Id);
        if (text.Length == 0)
            comments.Remove(key);
        else
            comments[key] = new(boardId, comments.GetValueOrDefault(key)?.ListId ?? card.ListId, card.Title, text);
    }

    /// <summary>
    /// The send of this Card's Comment that has yet to be answered, or null. A send can outlast the dialog it was
    /// started in.
    /// </summary>
    public Task<string?>? Sending(Guid cardId) => sends.GetValueOrDefault(Own(cardId));

    /// <summary>
    /// Sends what is typed for this Card, unless a send for it is on its way, which is then the one answered. The answer
    /// is null when the Comment is stored, and the text is then forgotten if it is still what was sent. Otherwise it
    /// says why not.
    /// </summary>
    /// <param name="send">Stores a text as a Comment: null when done, else why not.</param>
    public Task<string?> SendAsync(Guid cardId, Func<string, Task<string?>> send)
    {
        if (Sending(cardId) is { } onItsWay)
            return onItsWay;

        var key = Own(cardId);
        var sending = SendNowAsync();
        if (!sending.IsCompleted)
            sends[key] = sending;
        return sending;

        async Task<string?> SendNowAsync()
        {
            var text = this[cardId];
            try
            {
                var refusal = await send(text);
                if (refusal is null && comments.GetValueOrDefault(key)?.Text == text)
                    comments.Remove(key);
                return refusal;
            }
            catch (Exception failure) when (failure is HttpRequestException or TaskCanceledException)
            {
                // The server cannot be reached, or the request waited too long for an answer.
                return "The comment could not be sent. Try again.";
            }
            finally
            {
                sends.Remove(key);
            }
        }
    }

    /// <summary>The dialog of this Card is open.</summary>
    public void Opened(Guid cardId) => openCard = cardId;

    /// <summary>The dialog has closed, on this Board as last read: null when the User has lost it.</summary>
    public void Closed(BoardDto? board)
    {
        openCard = null;
        if (board is not null)
            Follow(board);
    }

    /// <summary>Takes the Board as just read, and shows back the text whose field the User can no longer get at.</summary>
    public void Follow(BoardDto board)
    {
        foreach (var (cardId, unsent) in Own(id => id == board.Id))
            unsent.ListId = board.Cards.FirstOrDefault(card => card.Id == cardId)?.ListId ?? unsent.ListId;

        if (!BoardPermissions.CanComment(board.Role))
        {
            ShowBack(board.Id);
            return;
        }

        foreach (var (cardId, unsent) in Own(id => id == board.Id))
        {
            // Losing the field once more shows the text back once more.
            if (!ListRemoval.HasTaken(board, cardId, unsent.ListId))
                unsent.ShownBack = false;
            else if (cardId != openCard)
                ShowBack(cardId, unsent);
        }
    }

    /// <summary>
    /// Whether text that has not been shown back was typed on a Card that has left this Board. It may have been moved,
    /// unseen, before it was archived, so <see cref="Follow(BoardDto, IReadOnlyList{ArchivedCardDto})"/> is to be told
    /// where it was archived from.
    /// </summary>
    public bool HasTextOffBoard(BoardDto board) => Own(id => id == board.Id)
        .Any(comment => !comment.Unsent.ShownBack && board.Cards.All(card => card.Id != comment.CardId));

    /// <summary>The same as <see cref="Follow(BoardDto)"/>, knowing the Board's Archived cards too.</summary>
    public void Follow(BoardDto board, IReadOnlyList<ArchivedCardDto> archived)
    {
        foreach (var (cardId, unsent) in Own(id => id == board.Id))
            unsent.ListId = archived.FirstOrDefault(card => card.Id == cardId)?.ListId ?? unsent.ListId;

        Follow(board);
    }

    /// <summary>The User has lost this Board: shows back what was typed there, once.</summary>
    public void ShowBack(Guid boardId) => ShowBackWhere(id => id == boardId);

    /// <summary>The same for every Board that is not one of the User's.</summary>
    public void ShowBackAllBut(IReadOnlyCollection<Guid> boardIds) => ShowBackWhere(id => !boardIds.Contains(id));

    private void ShowBackWhere(Func<Guid, bool> boards)
    {
        foreach (var (cardId, unsent) in Own(boards))
            ShowBack(cardId, unsent);
    }

    private void ShowBack(Guid cardId, Unsent unsent)
    {
        if (unsent.ShownBack)
            return;

        kept.Keep($"Comment on card “{unsent.CardTitle}”", unsent.Text, cardId);
        unsent.ShownBack = true;
    }

    private (Guid UserId, Guid CardId) Own(Guid cardId) => (session.User!.Id, cardId);

    private IEnumerable<(Guid CardId, Unsent Unsent)> Own(Func<Guid, bool> boards) => comments
        .Where(comment => comment.Key.UserId == session.User?.Id && boards(comment.Value.BoardId))
        .Select(comment => (comment.Key.CardId, comment.Value));
}

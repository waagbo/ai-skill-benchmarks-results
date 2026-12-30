using TaskBoard.Client.Auth;

namespace TaskBoard.Client.Components;

/// <summary>One text shown back: the field it was typed in, in words, and the Card if it was typed on one.</summary>
public sealed record KeptEntry(string Where, string Text, Guid? CardId = null);

/// <summary>
/// What a User typed and did not save, where the field has gone by no doing of their own: they became a Viewer, lost
/// the Board, or the List was removed. KeptTextPanel shows it until it is dismissed. It is kept in the app's memory
/// only, so until the page is reloaded, which signing out does too. Each User gets back their own only.
/// </summary>
public sealed class KeptText(SessionState session)
{
    private readonly List<(Guid UserId, KeptEntry Entry)> kept = [];

    /// <summary>Raised when there is more or less to show.</summary>
    public event Action? Changed;

    /// <summary>The signed-in User's, in the order they were kept.</summary>
    public IReadOnlyList<KeptEntry> Entries =>
        [.. kept.Where(item => item.UserId == session.User?.Id).Select(item => item.Entry)];

    /// <summary>Keeps the text, unless it is blank or is shown already.</summary>
    public void Keep(string where, string text, Guid? cardId = null)
    {
        var item = (session.User!.Id, new KeptEntry(where, text, cardId));
        if (string.IsNullOrWhiteSpace(text) || kept.Contains(item))
            return;

        kept.Add(item);
        Changed?.Invoke();
    }

    public void Dismiss(KeptEntry entry)
    {
        kept.Remove((session.User!.Id, entry));
        Changed?.Invoke();
    }
}

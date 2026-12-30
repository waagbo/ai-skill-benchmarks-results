using System.Net;

namespace TaskBoard.Client.State;

public enum CheckOutcome
{
    UpToDate,
    Fetch,
    Gone,
    SignedOut,

    /// <summary>The server or the network is away: keep what is shown and ask again.</summary>
    NoAnswer,
}

/// <summary>
/// Keeps an open board current. Answers can come back in another order than the questions were asked,
/// so each carries a ticket and none replaces a newer one.
/// </summary>
public sealed class BoardSync
{
    private long _asked;
    private long _shown;

    /// <summary>What the answer to "which revision is the board at?" calls for.</summary>
    public static CheckOutcome Read(HttpStatusCode status, long? revision, long? shown) => status switch
    {
        HttpStatusCode.OK when revision is not null => revision == shown ? CheckOutcome.UpToDate : CheckOutcome.Fetch,
        HttpStatusCode.NotFound => CheckOutcome.Gone,
        HttpStatusCode.Unauthorized => CheckOutcome.SignedOut,
        _ => CheckOutcome.NoAnswer,
    };

    public long Ask() => ++_asked;

    /// <summary>Whether this answer may go on the screen. Not while <paramref name="busy"/>, as during a drag.</summary>
    public bool Accepts(long ticket, bool busy)
    {
        if (busy || ticket <= _shown)
        {
            return false;
        }

        _shown = ticket;
        return true;
    }

    /// <summary>The screen has moved on by itself: whatever is underway was asked before that.</summary>
    public void Overtake() => _shown = _asked;
}

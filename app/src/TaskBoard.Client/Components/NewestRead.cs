namespace TaskBoard.Client.Components;

/// <summary>
/// For what is read from the server again and again, where the answers can come out of order: that of a read never
/// replaces that of one started later.
/// </summary>
public sealed class NewestRead
{
    private int started;
    private int shown; // The read that what is on screen is from.

    /// <summary>Call before reading. The number stands for this read in the calls below.</summary>
    public int Start() => ++started;

    /// <summary>Whether the answer of a read started later is shown already.</summary>
    public bool IsOutdated(int read) => read < shown;

    /// <summary>Call when the answer of this read is shown.</summary>
    public void Shown(int read) => shown = read;
}

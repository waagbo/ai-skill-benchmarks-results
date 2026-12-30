namespace TaskBoard.Client.State;

public enum CardNews
{
    None,

    /// <summary>Show the new values.</summary>
    Show,

    /// <summary>Keep what was typed, say that someone else changed the card and offer to load it.</summary>
    Warn,
}

public static class CardChanges
{
    public const string ByOthers = "Someone else has changed this card. Reload to see the latest version.";

    /// <summary>What an open dialog does: it never replaces unsaved input by itself.</summary>
    public static CardNews Read(int seenVersion, int currentVersion, bool unsavedInput) =>
        currentVersion == seenVersion ? CardNews.None
        : unsavedInput ? CardNews.Warn
        : CardNews.Show;
}

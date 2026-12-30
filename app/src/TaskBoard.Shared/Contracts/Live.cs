namespace TaskBoard.Shared.Contracts;

/// <summary>The live-update connection (SignalR). Only the server sends on it.</summary>
public static class LiveUpdatesContract
{
    public const string Path = "/live";

    /// <summary>Sent with the id of a Board that has changed, and nothing else. Read the Board again.</summary>
    public const string BoardChanged = "BoardChanged";

    /// <summary>The User has signed out somewhere: a page that has lost its session goes to sign-in.</summary>
    public const string CheckSession = "CheckSession";
}

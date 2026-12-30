namespace TaskBoard.Shared.Contracts;

/// <summary>The SignalR connection. It carries signals from the server to the browser, and nothing the other way.</summary>
public static class LiveContract
{
    public const string Path = "/api/live";

    /// <summary>The signal that a Board has changed. Its one argument is the Board's id.</summary>
    public const string BoardChanged = "BoardChanged";
}

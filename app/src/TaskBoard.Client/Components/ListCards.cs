namespace TaskBoard.Client.Components;

/// <summary>What cards a list has, asked before it is removed.</summary>
public enum ListCards
{
    /// <summary>No card. Also when the board could not be loaded: the server decides then.</summary>
    None,

    /// <summary>Cards, at least one of them on the screen.</summary>
    Shown,

    /// <summary>Cards, and the filter hides them all.</summary>
    AllHidden,

    /// <summary>There is nothing left to ask about: the removal goes no further.</summary>
    Unknown,
}

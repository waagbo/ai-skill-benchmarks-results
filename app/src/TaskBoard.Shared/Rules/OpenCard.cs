namespace TaskBoard.Shared.Rules;

/// <summary>What has happened to a Card since the card dialog read it.</summary>
public enum OpenCardState
{
    Unchanged,
    Changed,

    /// <summary>The Card is no longer on the Board.</summary>
    Gone,
}

/// <summary>How the Card in the card dialog compares with the Board as last read.</summary>
public static class OpenCard
{
    /// <param name="opened">The version of the Card that the dialog works from.</param>
    /// <param name="onBoard">The version the Board has, null when it does not have the Card.</param>
    public static OpenCardState StateOf(int opened, int? onBoard) =>
        onBoard is null ? OpenCardState.Gone
        : onBoard > opened ? OpenCardState.Changed
        : OpenCardState.Unchanged;
}

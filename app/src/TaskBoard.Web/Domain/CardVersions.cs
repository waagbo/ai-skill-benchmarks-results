namespace TaskBoard.Web.Domain;

public static class CardVersions
{
    public const string Outdated = "Someone else has changed this card. Reload to see the latest version.";

    /// <summary>A change is only applied to the card the user saw.</summary>
    public static bool Allows(int currentVersion, bool archived, int seenVersion) => !archived && currentVersion == seenVersion;
}

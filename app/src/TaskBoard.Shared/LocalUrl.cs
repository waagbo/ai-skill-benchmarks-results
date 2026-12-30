namespace TaskBoard.Shared;

public static class LocalUrl
{
    /// <summary>Whether <paramref name="url"/> is a path on this site, safe to return to after sign-in.</summary>
    public static bool IsLocal(string? url) =>
        url is ['/', ..]
        // "//host" and "/\host" are read by browsers as another site, and they skip tabs and line breaks.
        && url is not ['/', '/' or '\\', ..]
        && !url.Any(char.IsControl);
}

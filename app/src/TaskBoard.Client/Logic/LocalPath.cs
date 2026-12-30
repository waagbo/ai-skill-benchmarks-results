namespace TaskBoard.Client.Logic;

public static class LocalPath
{
    /// <summary>
    /// The path to go to after sign-in. A link could name another site as the return address,
    /// so anything but a path on this site means the start page.
    /// </summary>
    public static string OrStart(string? path) =>
        path is ['/', ..] && !path.StartsWith("//", StringComparison.Ordinal) && !path.Contains('\\')
            // A browser drops tabs and line breaks, which can turn a harmless path into "//elsewhere".
            && !path.Any(char.IsControl)
            ? path
            : "/";
}

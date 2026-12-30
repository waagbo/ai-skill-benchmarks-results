namespace TaskBoard.Client;

public static class Urls
{
    /// <summary>
    /// The page to open after sign-in. Only a path of this app: an address from a link must not lead elsewhere.
    /// </summary>
    public static string Local(string? returnUrl) =>
        returnUrl is ['/', ..] and not ['/', '/' or '\\', ..] && !returnUrl.Any(char.IsControl)
            ? returnUrl.TrimStart('/')
            : "";
}

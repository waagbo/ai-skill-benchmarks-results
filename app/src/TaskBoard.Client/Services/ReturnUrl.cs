namespace TaskBoard.Client.Services;

public static class ReturnUrl
{
    /// <summary>Where to go after signing in: only ever a page of this app, whatever the address bar says.</summary>
    /// <remarks>
    /// The "./" matters. Without it, what follows the slash could name a scheme of its own, and
    /// "/javascript:..." would run as script in the signed-in user's session.
    /// </remarks>
    /// <returns>An address relative to the base of the app.</returns>
    public static string Local(string? url) => url is ['/', ..] ? "./" + url.TrimStart('/') : "";
}

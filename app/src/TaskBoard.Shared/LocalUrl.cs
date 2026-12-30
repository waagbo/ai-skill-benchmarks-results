namespace TaskBoard.Shared;

public static class LocalUrl
{
    /// <summary>The path, if it can only lead to a page of this application; otherwise "/".</summary>
    public static string OrHome(string? url) =>
        // Browsers drop tabs and line breaks from an address, so "/\t/host" would mean "//host".
        url is ['/', .. var rest] && rest is not ['/' or '\\', ..] && !url.Any(char.IsControl) ? url : "/";
}

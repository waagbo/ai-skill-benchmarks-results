namespace TaskBoard.Shared;

public static class ReturnUrl
{
    /// <summary>
    /// Returns the address to open after sign-in. Anything that could leave this site becomes "/",
    /// so a crafted sign-in link cannot send the user elsewhere.
    /// </summary>
    public static string Sanitize(string? returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl)
            || returnUrl[0] != '/'
            || (returnUrl.Length > 1 && returnUrl[1] is '/' or '\\')
            || returnUrl.Any(c => c == '\\' || char.IsControl(c)))
        {
            return "/";
        }

        return returnUrl;
    }
}

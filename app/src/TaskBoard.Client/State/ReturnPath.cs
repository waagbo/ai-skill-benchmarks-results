namespace TaskBoard.Client.State;

public static class ReturnPath
{
    /// <summary>The address of the sign-in page that leads back to <paramref name="path"/> afterwards.</summary>
    public static string SignIn(string path) => $"login?returnUrl={Uri.EscapeDataString(path)}";

    /// <summary>
    /// Where to go after sign-in. Always a full address under the app's own base: a relative one could
    /// still be read as another site ("./https://elsewhere" resolves to a path that looks like a URL).
    /// </summary>
    public static string Resolve(string baseUri, string? requested)
    {
        if (string.IsNullOrEmpty(requested)
            || requested.StartsWith("//", StringComparison.Ordinal)
            || requested.Contains('\\')
            || !Uri.TryCreate(new Uri(baseUri), requested.TrimStart('/'), out var target)
            || !target.AbsoluteUri.StartsWith(baseUri, StringComparison.Ordinal))
        {
            return baseUri;
        }

        var path = target.AbsoluteUri[baseUri.Length..];
        return path.StartsWith("login", StringComparison.OrdinalIgnoreCase) ? baseUri : target.AbsoluteUri;
    }
}

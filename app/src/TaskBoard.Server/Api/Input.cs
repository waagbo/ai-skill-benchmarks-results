namespace TaskBoard.Server.Api;

/// <summary>The limits on text, applied by the server whatever the client did.</summary>
public static class Input
{
    /// <summary>A name or title: trimmed, not blank, not too long.</summary>
    public static IResult? Required(string? value, int max, string what, out string clean)
    {
        clean = value?.Trim() ?? "";
        return clean.Length == 0 ? Problems.Invalid($"{what} cannot be blank.") : Length(clean, max, what);
    }

    /// <summary>An email address as typed. PostgreSQL cannot hold the null character, so no account has one.</summary>
    public static string Email(string? value) => value?.Replace("\0", "�").Trim() ?? "";

    public static IResult? Length(string value, int max, string what) =>
        value.Length > max ? Problems.Invalid($"{what} can have up to {max:N0} characters.")
        // PostgreSQL cannot store the null character.
        : value.Contains('\0') ? Problems.Invalid($"{what} holds a character that cannot be stored.")
        : null;
}

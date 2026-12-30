namespace TaskBoard.Contracts;

public static class TextRules
{
    /// <summary>
    /// The trimmed text, or null when it is empty, longer than <paramref name="max"/> or cannot be
    /// stored.
    /// </summary>
    public static string? Clean(string? value, int max)
    {
        var trimmed = value?.Trim();
        return trimmed is { Length: > 0 } && trimmed.Length <= max && CanBeStored(trimmed) ? trimmed : null;
    }

    /// <summary>PostgreSQL text cannot hold the NUL character.</summary>
    public static bool CanBeStored(string value) => !value.Contains('\0');
}

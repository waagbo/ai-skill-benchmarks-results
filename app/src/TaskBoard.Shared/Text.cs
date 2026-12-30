namespace TaskBoard.Shared;

public static class Text
{
    /// <summary>A name or title with the surrounding spaces removed, or null when it is not 1 to <paramref name="max"/> characters.</summary>
    public static string? Name(string value, int max)
    {
        var name = value.Trim();
        // PostgreSQL cannot store the NUL character.
        return name.Length >= 1 && name.Length <= max && !name.Contains('\0') ? name : null;
    }
}

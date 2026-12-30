namespace TaskBoard.Shared.Lists;

public static class ListName
{
    public const int MaxLength = 100;

    /// <returns>Why the name, without surrounding spaces, cannot be used, or null when it can.</returns>
    public static string? Error(string? name) => (name ?? "").Trim().Length switch
    {
        0 => "Enter a name for the list.",
        > MaxLength => $"Use at most {MaxLength} characters.",
        _ => null,
    };
}

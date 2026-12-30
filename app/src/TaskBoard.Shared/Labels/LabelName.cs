namespace TaskBoard.Shared.Labels;

public static class LabelName
{
    public const int MaxLength = 50;

    /// <returns>Why the name, without surrounding spaces, cannot be used, or null when it can.</returns>
    public static string? Error(string? name) => (name ?? "").Trim().Length switch
    {
        0 => "Enter a name for the label.",
        > MaxLength => $"Use at most {MaxLength} characters.",
        _ => null,
    };
}

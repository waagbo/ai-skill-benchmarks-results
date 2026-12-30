namespace TaskBoard.Shared.Cards;

public static class CardDescription
{
    public const int MaxLength = 10_000;

    /// <returns>Why the description cannot be used, or null when it can.</returns>
    public static string? Error(string? description) =>
        description?.Length > MaxLength ? $"Use at most {MaxLength} characters in the description." : null;
}

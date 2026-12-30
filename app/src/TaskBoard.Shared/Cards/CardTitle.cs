namespace TaskBoard.Shared.Cards;

public static class CardTitle
{
    public const int MaxLength = 200;

    /// <returns>Why the title, without surrounding spaces, cannot be used, or null when it can.</returns>
    public static string? Error(string? title) => (title ?? "").Trim().Length switch
    {
        0 => "Enter a title for the card.",
        > MaxLength => $"Use at most {MaxLength} characters.",
        _ => null,
    };
}

namespace TaskBoard.Rules;

/// <summary>Whether a Card's description is valid. It is stored as typed.</summary>
public static class Descriptions
{
    public const int MaxLength = 10_000;

    /// <summary>What is wrong with the description, in words for the User, or null if nothing is.</summary>
    public static string? Problem(string description)
    {
        if (description.Length > MaxLength)
        {
            return $"A description can be at most {MaxLength} characters.";
        }

        // The database can't store a null character.
        return description.Contains('\0') ? "A description can't contain the null character." : null;
    }
}

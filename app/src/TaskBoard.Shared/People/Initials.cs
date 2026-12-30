namespace TaskBoard.Shared.People;

/// <summary>How a person is shown where there is no room for the name.</summary>
public static class Initials
{
    public static string Of(string? name)
    {
        var words = (name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var letters = words.Length switch
        {
            0 => "",
            1 => words[0][..1],
            _ => words[0][..1] + words[^1][..1],
        };
        return letters.ToUpperInvariant();
    }
}

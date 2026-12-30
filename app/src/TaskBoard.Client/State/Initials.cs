namespace TaskBoard.Client.State;

public static class Initials
{
    private static readonly string[] Colors = ["purple", "blue", "pink", "orange", "green"];

    public static string Of(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length switch
        {
            0 => "?",
            1 => words[0][..1].ToUpperInvariant(),
            _ => string.Concat(words[0][..1], words[^1][..1]).ToUpperInvariant(),
        };
    }

    /// <summary>The same name always gets the same colour.</summary>
    public static string ColorOf(string name) => Colors[name.Sum(c => c) % Colors.Length];
}

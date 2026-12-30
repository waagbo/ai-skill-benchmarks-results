namespace TaskBoard.Client.Services;

public static class Avatars
{
    private static readonly string[] Colours = ["avatar-purple", "avatar-blue", "avatar-teal", "avatar-orange", "avatar-green"];

    public static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length switch
        {
            0 => "?",
            1 => words[0][..1].ToUpperInvariant(),
            _ => $"{words[0][0]}{words[^1][0]}".ToUpperInvariant(),
        };
    }

    /// <summary>The same name always gets the same colour, on every board and after every restart.</summary>
    public static string ColourClass(string name) => Colours[name.Sum(c => c) % Colours.Length];
}

namespace TaskBoard.Shared;

public enum AvatarColor
{
    Blue,
    Green,
    Peach,
    Purple,
    Pink,
}

public static class People
{
    public static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return words switch
        {
            [] => "?",
            [var only] => only[..1].ToUpperInvariant(),
            [var first, .., var last] => string.Concat(first.AsSpan(0, 1), last.AsSpan(0, 1)).ToUpperInvariant(),
        };
    }

    /// <summary>The same person always gets the same colour.</summary>
    public static AvatarColor ColorOf(string name) =>
        (AvatarColor)(Initials(name).Sum(c => c) % Enum.GetValues<AvatarColor>().Length);
}

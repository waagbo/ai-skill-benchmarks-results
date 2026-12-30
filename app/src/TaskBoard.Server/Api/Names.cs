namespace TaskBoard.Server.Api;

/// <summary>What the name of a Board, a List or a Label, and the title of a Card, must be.</summary>
internal static class Names
{
    /// <summary>
    /// The name trimmed, as it is to be stored, and the refusal when that leaves nothing or too much.
    /// </summary>
    public static (string Name, IResult? Refused) Check(
        string given, int maxLength, string thing, string called = "name")
    {
        var name = given.Trim();
        var fits = name.Length > 0 && name.Length <= maxLength;
        return (name, fits ? null : Refuse.BadRequest($"A {thing} needs a {called} of at most {maxLength} characters."));
    }
}

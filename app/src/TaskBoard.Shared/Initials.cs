using System.Globalization;

namespace TaskBoard.Shared;

public static class Initials
{
    /// <summary>The first letters of the first and the last word of a name.</summary>
    public static string Of(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var letters = words switch
        {
            [] => "",
            [var only] => StringInfo.GetNextTextElement(only),
            [var first, .., var last] => StringInfo.GetNextTextElement(first) + StringInfo.GetNextTextElement(last),
        };
        return letters.ToUpperInvariant();
    }
}

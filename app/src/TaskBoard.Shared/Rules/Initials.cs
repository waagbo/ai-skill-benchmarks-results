using System.Globalization;

namespace TaskBoard.Shared.Rules;

public static class Initials
{
    /// <summary>The letters that stand for a person: of the first and the last word of their name.</summary>
    public static string Of(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length switch
        {
            0 => "",
            1 => Letter(words[0]),
            _ => Letter(words[0]) + Letter(words[^1]),
        };
    }

    private static string Letter(string word) => StringInfo.GetNextTextElement(word).ToUpperInvariant();
}

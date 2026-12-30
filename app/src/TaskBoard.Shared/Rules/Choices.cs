namespace TaskBoard.Shared.Rules;

/// <summary>What a field of the card dialog offers, while others change the Board.</summary>
public static class Choices
{
    /// <summary>
    /// What the Board offers now and, so that it stays in sight and can be unchosen, what is chosen that it no longer
    /// offers: that keeps its place and is as it was last shown.
    /// </summary>
    /// <param name="before">What the field showed last.</param>
    public static IReadOnlyList<T> Keeping<T, TId>(
        IEnumerable<T> offered, IEnumerable<T> before, Func<T, TId> id, Func<T, bool> chosen)
    {
        var choices = offered.ToList();
        var next = 0;
        foreach (var shown in before)
        {
            var at = choices.FindIndex(choice => Equals(id(choice), id(shown)));
            if (at >= 0)
            {
                next = at + 1;
            }
            else if (chosen(shown))
            {
                choices.Insert(next++, shown);
            }
        }

        return choices;
    }
}

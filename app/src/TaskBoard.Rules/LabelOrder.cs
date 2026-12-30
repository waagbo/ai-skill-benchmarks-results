namespace TaskBoard.Rules;

/// <summary>A Card's Labels stand in the order they were put on.</summary>
public static class LabelOrder
{
    /// <summary>The Card's Labels with this one ticked on or off.</summary>
    public static List<T> Tick<T>(IEnumerable<T> labels, T label, bool on)
    {
        var result = labels.ToList();
        if (!on)
        {
            result.Remove(label);
        }
        else if (!result.Contains(label))
        {
            result.Add(label);
        }

        return result;
    }
}

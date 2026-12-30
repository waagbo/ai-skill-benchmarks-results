namespace TaskBoard.Api.Endpoints;

public static class Validation
{
    public static IResult Invalid(string message) => Results.Problem(message, statusCode: StatusCodes.Status400BadRequest);

    /// <summary>Trims a required text. Null when it is empty or too long.</summary>
    public static string? Required(string? value, int max)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) || text.Length > max ? null : text;
    }

    /// <summary>Puts an item at a new place and numbers the whole sequence again.</summary>
    public static void Place<T>(List<T> ordered, T item, int index, Action<T, int> setPosition)
    {
        ordered.Remove(item);
        ordered.Insert(Math.Clamp(index, 0, ordered.Count), item);
        Number(ordered, setPosition);
    }

    public static void Number<T>(IEnumerable<T> ordered, Action<T, int> setPosition)
    {
        var position = 0;
        foreach (var item in ordered)
        {
            setPosition(item, position++);
        }
    }
}

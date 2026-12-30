namespace TaskBoard.Web.Api;

/// <summary>Error answers. The <c>detail</c> text is written for the user; the client shows it as it is.</summary>
public static class Problems
{
    public static IResult Invalid(string detail) => Results.Problem(detail, statusCode: StatusCodes.Status400BadRequest);

    public static IResult Forbidden(string detail) => Results.Problem(detail, statusCode: StatusCodes.Status403Forbidden);

    public static IResult NotFound(string detail) => Results.Problem(detail, statusCode: StatusCodes.Status404NotFound);

    public static IResult Conflict(string detail) => Results.Problem(detail, statusCode: StatusCodes.Status409Conflict);

    /// <summary>Trims <paramref name="value"/> and says whether something is left that fits.</summary>
    public static bool TryText(string value, int maxLength, out string text)
    {
        text = value.Trim();
        return text.Length > 0 && text.Length <= maxLength;
    }
}

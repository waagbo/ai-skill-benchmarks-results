using TaskBoard.Shared;

namespace TaskBoard.Web.Api;

public static class ApiSetup
{
    public static void MapBoardApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").AddEndpointFilter(async (context, next) =>
        {
            var request = context.HttpContext.Request;
            if (!HttpMethods.IsGet(request.Method) && !request.Headers.ContainsKey(ApiHeaders.Csrf))
                return Results.BadRequest(new ErrorDto("Missing request header."));
            return await next(context);
        });

        api.MapAuth();
        var secured = api.MapGroup("").RequireAuthorization();
        secured.MapBoards();
        secured.MapCards();

        // Unknown API paths must not fall through to the client application.
        api.Map("/{**path}", () => Results.NotFound()).RequireAuthorization();
    }

    public static IResult Invalid(string message) => Results.BadRequest(new ErrorDto(message));

    /// <summary>Trims a required single-line text and checks its length.</summary>
    public static bool TryClean(string? value, int maxLength, out string cleaned)
    {
        cleaned = value?.Trim() ?? "";
        return cleaned.Length > 0 && cleaned.Length <= maxLength;
    }
}

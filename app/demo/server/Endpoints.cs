using System.Text;

namespace DataTable.Demo;

public static class Endpoints
{
    private const int MaxBody = 16 * 1024;

    public static void MapOrders(this IEndpointRouteBuilder app, string data)
    {
        // All orders, for the table that does the work in the browser.
        app.MapGet("/api/orders", () => Results.File(data, "application/json"));

        // One page, for the table that leaves the work to the server.
        app.MapPost("/api/orders/query", async (HttpRequest request, OrderStore orders) =>
        {
            var body = new byte[MaxBody + 1];
            var length = await request.Body.ReadAtLeastAsync(body, body.Length, throwOnEndOfStream: false, request.HttpContext.RequestAborted);
            if (length > MaxBody) return Refuse("The request is too long.");
            try
            {
                return Results.Ok(orders.Query(OrderQuery.Parse(Encoding.UTF8.GetString(body, 0, length))));
            }
            catch (BadQueryException bad)
            {
                return Refuse(bad.Message);
            }
        });
    }

    public static void MapPages(this WebApplication app)
    {
        IResult Page(string file) => Results.File(Path.Combine(app.Environment.WebRootPath, file), "text/html; charset=utf-8");
        app.MapGet("/", () => Page("index.html"));
        app.MapGet("/demo/html", () => Page("demo/html.html"));
        app.MapGet("/demo/react", () => Page("demo/react.html"));
        app.MapGet("/demo/blazor", () => Page("demo/blazor.html"));
    }

    // Every kind of bad input gets status 400, also one that is too long.
    private static IResult Refuse(string message) => Results.Json(new { error = message }, statusCode: StatusCodes.Status400BadRequest);
}

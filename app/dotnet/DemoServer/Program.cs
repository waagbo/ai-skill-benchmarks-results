using System.Text.Json;
using DemoBlazor;
using DemoServer;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(services =>
{
    // The file the browser gets too, so that both sources start from the same orders.
    var file = services.GetRequiredService<IWebHostEnvironment>().WebRootFileProvider.GetFileInfo("orders.json");
    using var stream = file.CreateReadStream();
    return new OrderQuery(JsonSerializer.Deserialize<List<Order>>(stream, JsonSerializerOptions.Web)!);
});

var app = builder.Build();

app.MapStaticAssets();
foreach (var demo in new[] { "html", "react" })
{
    app.MapGet($"/demo/{demo}", (IWebHostEnvironment env) => Page(env, $"demo/{demo}/index.html"));
}
app.MapGet("/", (IWebHostEnvironment env) => Page(env, "docs/index.html"));
app.MapGet("/demo/blazor", (IWebHostEnvironment env) => Page(env, "index.html"));

app.MapPost("/api/orders/query", (TableQuery query, OrderQuery orders) =>
{
    try
    {
        return Results.Ok(orders.Run(query));
    }
    catch (InvalidQueryException invalid)
    {
        return Results.Problem(invalid.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});

app.Run();

static IResult Page(IWebHostEnvironment env, string path) =>
    Results.Stream(env.WebRootFileProvider.GetFileInfo(path).CreateReadStream(), "text/html; charset=utf-8");

public partial class Program;

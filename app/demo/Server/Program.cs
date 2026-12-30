using System.Text.Json;
using DataTable.Blazor;
using Demo.Client;
using Demo.Server;

// The published site finds its files wherever it is started from.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.AllowOutOfOrderMetadataProperties = true);
var app = builder.Build();

var files = app.Environment.WebRootFileProvider;
using var data = files.GetFileInfo("data/orders.json").CreateReadStream();
var orders = JsonSerializer.Deserialize<List<Order>>(data, JsonSerializerOptions.Web)!;

app.MapStaticAssets();

// Each page has an address without a file name, and the query string stays as it is.
foreach (var (address, file) in new[]
{
    ("/", "docs.html"),
    ("/demo/html", "demo/html/index.html"),
    ("/demo/react", "demo/react/index.html"),
    ("/demo/blazor", "index.html"),
})
{
    app.MapGet(address, () => Results.Stream(files.GetFileInfo(file).CreateReadStream(), "text/html; charset=utf-8"));
}

app.MapPost("/api/orders", (DataTableQuery query) =>
{
    try
    {
        return Results.Ok(OrderQuery.Run(orders, query));
    }
    catch (ArgumentException exception)
    {
        return Results.Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
    }
});

app.Run(app.Configuration["urls"] ?? "http://localhost:5090");

using System.Text.Json;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    // Next to the published program, wherever it is started from.
    ContentRootPath = AppContext.BaseDirectory,
});
// A name of this project's own: PORT is set on many machines, for something else.
builder.WebHost.UseUrls($"http://localhost:{Environment.GetEnvironmentVariable("DATA_TABLE_PORT") ?? "5090"}");

var app = builder.Build();
app.MapStaticAssets();

var ordersFile = Path.Combine(AppContext.BaseDirectory, "orders.json");
var orders = JsonSerializer.Deserialize<Order[]>(File.ReadAllBytes(ordersFile), JsonSerializerOptions.Web)!;
// All orders, for a Browser source.
app.MapGet("/api/orders", () => Results.File(ordersFile, "application/json"));
// One page of them, for a Server source.
app.MapPost("/api/orders/query", (Query query) =>
    query.Page < 1 || query.PageSize < 1 ? Results.BadRequest() : Results.Ok(Orders.Run(orders, query)));

// Pages without ".html" in their address.
foreach (var (address, file) in new[]
{
    ("/", "index.html"),
    ("/demo/html", "demo/html/index.html"),
    ("/demo/react", "demo/react/index.html"),
})
{
    app.MapGet(address, (IWebHostEnvironment host) => Results.File(Path.Combine(host.WebRootPath, file), "text/html; charset=utf-8"));
}
app.MapFallbackToFile("/demo/blazor/{*path:nonfile}", "demo/blazor/index.html");

app.Run();

using System.Text.Json;
using DataTable.Blazor;
using DemoBlazor;
using DemoSite;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5090");
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.AllowOutOfOrderMetadataProperties = true);

var app = builder.Build();

var ordersFile = Path.Combine(AppContext.BaseDirectory, "data", "orders.json");
var orders = JsonSerializer.Deserialize<List<Order>>(File.ReadAllBytes(ordersFile), JsonSerializerOptions.Web)!;

IResult Page(string file) => Results.File(Path.Combine(app.Environment.WebRootPath, file), "text/html; charset=utf-8");

app.MapGet("/", () => Page("docs.html"));
app.MapGet("/demo/html", () => Page("demo/html/index.html"));
app.MapGet("/demo/react", () => Page("demo/react/index.html"));
app.MapGet("/demo/blazor", () => Page("index.html"));

// All orders, for the tables that work in the browser.
app.MapGet("/data/orders.json", () => Results.File(ordersFile, "application/json"));

// One page of orders, for the tables that leave the work to the server.
app.MapPost("/api/orders", (DataTableQuery query) =>
    OrderQuery.IsValid(query) ? Results.Ok(OrderQuery.Run(orders, query)) : Results.BadRequest());

app.MapStaticAssets();

app.Run();

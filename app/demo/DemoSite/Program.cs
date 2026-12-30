using DataTable.Blazor;
using DemoSite;

var builder = WebApplication.CreateBuilder(args);
// Accept the "type" of a filter wherever it stands in the object.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.AllowOutOfOrderMetadataProperties = true);
builder.Services.AddSingleton<OrderStore>();

var app = builder.Build();
app.Services.GetRequiredService<OrderStore>(); // Read the orders before the first request.

// The data source of the server demos: one page of orders for a query of the table.
app.MapPost("/api/orders", (DataTableQuery query, OrderStore store) =>
    store.Find(query) is { } page ? Results.Ok(page) : Results.BadRequest());

app.MapStaticAssets();
app.MapFallbackToFile("/", "index.html");
app.MapFallbackToFile("/demo/html", "demo/html/index.html");
app.MapFallbackToFile("/demo/react", "demo/react/index.html");
app.MapFallbackToFile("/demo/blazor", "demo/blazor/index.html");

app.Run();

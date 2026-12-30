using DataTable.Blazor;

namespace DemoBlazor;

public sealed record Item(string Id, string Product, int Quantity, decimal Price);

public sealed record Shipment(string Id, string Carrier, DateOnly Sent, decimal Weight, IReadOnlyList<Item> Items);

public sealed record Order(
    string Id,
    string Customer,
    string Country,
    string Status,
    DateOnly Ordered,
    DateOnly? Delivered,
    decimal Total,
    IReadOnlyList<Shipment> Shipments);

/// <summary>The "Orders" table of the demos: its columns and nested tables.</summary>
public static class OrderTable
{
    public static readonly IReadOnlyList<Choice> Statuses =
    [
        new("New") { Color = "#8a94a3" },
        new("Packed") { Color = "#8b5cf6" },
        new("Shipped") { Color = "#2f7de1" },
        new("Delivered") { Color = "#1f9d61" },
        new("Returned") { Color = "#e0662a" },
    ];

    public static readonly IReadOnlyList<Column> Columns =
    [
        new("id", "Order"),
        new("customer", "Customer"),
        new("country", "Country"),
        new("status", "Status") { Type = ColumnType.Status, Choices = Statuses },
        new("ordered", "Ordered") { Type = ColumnType.Date },
        new("delivered", "Delivered") { Type = ColumnType.Date },
        new("total", "Total") { Type = ColumnType.Number, Decimals = 2 },
    ];

    public static readonly NestedTable Nested = new(
        "shipments",
        "Shipments",
        [
            new("id", "Shipment"),
            new("carrier", "Carrier"),
            new("sent", "Sent") { Type = ColumnType.Date },
            new("weight", "Weight (kg)") { Type = ColumnType.Number, Decimals = 1 },
        ])
    {
        Nested = new(
            "items",
            "Items",
            [
                new("id", "Item"),
                new("product", "Product"),
                new("quantity", "Quantity") { Type = ColumnType.Number },
                new("price", "Price") { Type = ColumnType.Number, Decimals = 2 },
            ]),
    };
}

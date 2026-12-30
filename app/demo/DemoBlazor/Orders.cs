using DataTable.Blazor;

namespace DemoBlazor;

// The orders in data/orders.json. The server reads them into the same types.

public sealed record Order(
    string Id,
    string Customer,
    string Country,
    string Status,
    DateOnly Ordered,
    DateOnly? Delivered,
    double Total,
    IReadOnlyList<Shipment> Shipments);

public sealed record Shipment(string Id, string Carrier, DateOnly Sent, double Weight, IReadOnlyList<Item> Items);

public sealed record Item(string Id, string Product, int Quantity, double Price);

/// <summary>How the orders are shown.</summary>
public static class OrderTable
{
    public static readonly IReadOnlyList<DataTableColumn> Columns =
    [
        new("id", "Order"),
        new("customer", "Customer"),
        new("country", "Country"),
        new("status", "Status", DataTableColumnType.Status)
        {
            Options =
            [
                new("New", Color: "#8a94a6"),
                new("Packed", Color: "#8b5cf6"),
                new("Shipped", Color: "#2b7de9"),
                new("Delivered", Color: "#1a9e5c"),
                new("Returned", Color: "#e2621b"),
            ],
        },
        new("ordered", "Ordered", DataTableColumnType.Date),
        new("delivered", "Delivered", DataTableColumnType.Date),
        new("total", "Total", DataTableColumnType.Number) { Decimals = 2 },
    ];

    public static readonly DataTableNested Shipments = new("shipments",
    [
        new("id", "Shipment"),
        new("carrier", "Carrier"),
        new("sent", "Sent", DataTableColumnType.Date),
        new("weight", "Weight (kg)", DataTableColumnType.Number) { Decimals = 1 },
    ])
    {
        Label = "Shipments",
        Nested = new("items",
        [
            new("id", "Item"),
            new("product", "Product"),
            new("quantity", "Quantity", DataTableColumnType.Number) { Decimals = 0 },
            new("price", "Price", DataTableColumnType.Number) { Decimals = 2 },
        ])
        {
            Label = "Items",
        },
    };
}

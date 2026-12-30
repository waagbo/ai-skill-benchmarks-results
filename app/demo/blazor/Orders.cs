using DataTable.Blazor;

namespace OrdersDemo;

public sealed record Order(string Id, string Customer, string Country, string Status, DateOnly Ordered, DateOnly? Delivered, double Total, IReadOnlyList<Shipment> Shipments);

public sealed record Shipment(string Id, string Carrier, DateOnly Sent, double Weight, IReadOnlyList<Item> Items);

public sealed record Item(string Id, string Product, int Quantity, double Price);

public static class Orders
{
    public static readonly IReadOnlyList<DataTableColumn> Columns =
    [
        new("id", "Order") { Width = 150 },
        new("customer", "Customer") { Width = 190 },
        new("country", "Country") { Width = 145 },
        new("status", "Status")
        {
            Type = DataTableColumnType.Status,
            Width = 140,
            Choices =
            [
                new("New", DataTableColor.Grey),
                new("Packed", DataTableColor.Purple),
                new("Shipped", DataTableColor.Blue),
                new("Delivered", DataTableColor.Green),
                new("Returned", DataTableColor.Orange),
            ],
        },
        new("ordered", "Ordered") { Type = DataTableColumnType.Date, Width = 150 },
        new("delivered", "Delivered") { Type = DataTableColumnType.Date, Width = 165 },
        new("total", "Total") { Type = DataTableColumnType.Number, Decimals = 2, Width = 140 },
    ];

    public static readonly DataTableNested Nested = new("shipments",
    [
        new("id", "Shipment"),
        new("carrier", "Carrier"),
        new("sent", "Sent") { Type = DataTableColumnType.Date },
        new("weight", "Weight (kg)") { Type = DataTableColumnType.Number, Decimals = 1 },
    ])
    {
        Label = "Shipments",
        Nested = new("items",
        [
            new("id", "Item"),
            new("product", "Product"),
            new("quantity", "Quantity") { Type = DataTableColumnType.Number, Decimals = 0 },
            new("price", "Price") { Type = DataTableColumnType.Number, Decimals = 2 },
        ])
        { Label = "Items" },
    };
}

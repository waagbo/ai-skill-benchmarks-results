using DataTable.Blazor;

namespace Demo.Client;

/// <summary>The columns of the orders, as <c>demo/web/shared/orders.js</c> has them for the other demos.</summary>
public static class OrderTable
{
    public static readonly IReadOnlyList<DataTableColumn> Columns =
    [
        new() { Field = "id", Header = "Order" },
        new() { Field = "customer", Header = "Customer" },
        new() { Field = "country", Header = "Country" },
        new()
        {
            Field = "status", Header = "Status", Type = DataTableColumnType.Status,
            Choices =
            [
                new("New", DataTableColor.Grey),
                new("Packed", DataTableColor.Purple),
                new("Shipped", DataTableColor.Blue),
                new("Delivered", DataTableColor.Green),
                new("Returned", DataTableColor.Orange),
            ],
        },
        new() { Field = "ordered", Header = "Ordered", Type = DataTableColumnType.Date },
        new() { Field = "delivered", Header = "Delivered", Type = DataTableColumnType.Date },
        new() { Field = "total", Header = "Total", Type = DataTableColumnType.Number, Decimals = 2 },
    ];

    public static readonly DataTableNested Shipments = new()
    {
        Field = "shipments",
        Label = "Shipments",
        Columns =
        [
            new() { Field = "id", Header = "Shipment" },
            new() { Field = "carrier", Header = "Carrier" },
            new() { Field = "sent", Header = "Sent", Type = DataTableColumnType.Date },
            new() { Field = "weight", Header = "Weight (kg)", Type = DataTableColumnType.Number, Decimals = 1 },
        ],
        Nested = new()
        {
            Field = "items",
            Label = "Items",
            Columns =
            [
                new() { Field = "id", Header = "Item" },
                new() { Field = "product", Header = "Product" },
                new() { Field = "quantity", Header = "Quantity", Type = DataTableColumnType.Number, Decimals = 0 },
                new() { Field = "price", Header = "Price", Type = DataTableColumnType.Number, Decimals = 2 },
            ],
        },
    };
}

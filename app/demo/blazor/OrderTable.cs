using DataTable.Blazor;
using static DataTable.Blazor.DataTableColumnType;

namespace DemoBlazor;

/// <summary>The columns of the tables of orders, shipments and items.</summary>
public static class OrderTable
{
    public static readonly DataTableColumn[] Columns =
    [
        new("id", "Order"),
        new("customer", "Customer"),
        new("country", "Country"),
        new("status", "Status", Status)
        {
            Choices =
            [
                new("New", "#8b94a3"),
                new("Packed", "#8b5cf6"),
                new("Shipped", "#2f7de1"),
                new("Delivered", "#1f9d61"),
                new("Returned", "#d9632b"),
            ],
        },
        new("ordered", "Ordered", Date),
        new("delivered", "Delivered", Date),
        new("total", "Total", Number) { Decimals = 2 },
    ];

    public static readonly DataTableNested Shipments = new(
        "shipments",
        [
            new("id", "Shipment"),
            new("carrier", "Carrier"),
            new("sent", "Sent", Date),
            new("weight", "Weight (kg)", Number) { Decimals = 1 },
        ])
    {
        Label = "Shipments",
        Nested = new(
            "items",
            [
                new("id", "Item"),
                new("product", "Product"),
                new("quantity", "Quantity", Number) { Decimals = 0 },
                new("price", "Price", Number) { Decimals = 2 },
            ])
        {
            Label = "Items",
        },
    };
}

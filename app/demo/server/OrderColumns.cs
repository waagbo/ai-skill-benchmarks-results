namespace DataTable.Demo;

public enum ColumnType { Text, Number, Date, Status }

/// <summary>A column of the orders that can be filtered and sorted.</summary>
public sealed record OrderColumn(string Field, ColumnType Type, Func<Order, string?>? Text = null, Func<Order, double>? Number = null);

public static class OrderColumns
{
    /// <summary>The statuses, in the order in which they sort.</summary>
    public static readonly string[] Statuses = ["New", "Packed", "Shipped", "Delivered", "Returned"];

    public static readonly IReadOnlyDictionary<string, OrderColumn> All = new OrderColumn[]
    {
        new("id", ColumnType.Text, Text: o => o.Id),
        new("customer", ColumnType.Text, Text: o => o.Customer),
        new("country", ColumnType.Text, Text: o => o.Country),
        new("status", ColumnType.Status, Text: o => o.Status),
        new("ordered", ColumnType.Date, Text: o => o.Ordered),
        new("delivered", ColumnType.Date, Text: o => o.Delivered),
        new("total", ColumnType.Number, Number: o => o.Total),
    }.ToDictionary(c => c.Field, StringComparer.Ordinal);
}

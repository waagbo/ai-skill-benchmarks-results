namespace DataTable.Demo;

// The orders as data/generate.mjs writes them. Dates are YYYY-MM-DD.
public sealed record Order(string Id, string Customer, string Country, string Status, string Ordered, string? Delivered, double Total, Shipment[] Shipments);

public sealed record Shipment(string Id, string Carrier, string Sent, double Weight, Item[] Items);

public sealed record Item(string Id, string Product, int Quantity, double Price);

/// <summary>One page, and how many orders match in all.</summary>
public sealed record OrderPage(IReadOnlyList<Order> Rows, int Total);

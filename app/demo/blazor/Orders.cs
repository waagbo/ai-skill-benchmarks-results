namespace DemoBlazor;

public sealed record Order(
    string Id,
    string Customer,
    string Country,
    string Status,
    DateOnly Ordered,
    DateOnly? Delivered,
    decimal Total,
    IReadOnlyList<Shipment> Shipments);

public sealed record Shipment(string Id, string Carrier, DateOnly Sent, decimal Weight, IReadOnlyList<Item> Items);

public sealed record Item(string Id, string Product, int Quantity, decimal Price);

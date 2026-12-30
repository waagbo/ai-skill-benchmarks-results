using System.Text.Json;
using System.Text.Json.Serialization;

namespace DemoBlazor;

/// <summary>JSON metadata made at build time, which reads 10,000 orders much faster than reflection.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(List<Order>))]
public sealed partial class OrderJson : JsonSerializerContext;

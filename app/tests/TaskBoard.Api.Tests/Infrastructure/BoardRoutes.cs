using System.Collections;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>A route that changes something on a Board, as the server has it.</summary>
public sealed record BoardChange(string Method, string Route, Type? Body)
{
    /// <summary>
    /// A request for this Board. A List, Card or the like that the path names need not exist, so this is for what
    /// is decided before looking for it.
    /// </summary>
    public HttpRequestMessage On(Guid boardId) =>
        new(
            new HttpMethod(Method),
            Regex.Replace(Route.Replace("{boardId:guid}", boardId.ToString()), @"\{[^}]*\}", Guid.NewGuid().ToString()))
        {
            // A body that cannot be read is refused before anything of ours runs.
            Content = Body is null ? null : JsonContent.Create(Sample(Body)),
        };

    public override string ToString() => $"{Method} {Route}";

    /// <summary>Some JSON that reads as this request type.</summary>
    private static JsonNode? Sample(Type type) =>
        type == typeof(string) ? "x"
        : type.IsAssignableTo(typeof(IEnumerable)) ? new JsonArray()
        : type.IsValueType ? JsonSerializer.SerializeToNode(Activator.CreateInstance(type), type)
        : new JsonObject(type.GetProperties().Select(property => KeyValuePair.Create(
            JsonNamingPolicy.CamelCase.ConvertName(property.Name), Sample(property.PropertyType))));
}

public static class BoardRoutes
{
    /// <summary>
    /// Every change on a Board, taken from the server's own route list, so that a test also covers endpoints added
    /// later.
    /// </summary>
    public static IReadOnlyList<BoardChange> BoardChanges(this TaskBoardApp app) =>
    [
        .. app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api/boards/{"))
            .SelectMany(endpoint =>
                (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET", "POST", "PUT", "DELETE"])
                    .Where(method => method != "GET")
                    .Select(method => new BoardChange(method, endpoint.RoutePattern.RawText!,
                        endpoint.Metadata.GetMetadata<IAcceptsMetadata>()?.RequestType))),
    ];
}

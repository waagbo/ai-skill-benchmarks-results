using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared;

namespace TaskBoard.Client.Tests;

/// <summary>Stands for the server. A test says what each route answers and reads what the client sent.</summary>
public sealed class FakeApi : HttpMessageHandler
{
    private readonly Dictionary<string, Func<Task<HttpResponseMessage>>> _routes = [];

    public List<(string Route, string Body)> Requests { get; } = [];

    public FakeApi()
    {
        On("GET /api/antiforgery", new AntiforgeryDto("token"));
    }

    /// <summary>The bodies sent to a route, as objects.</summary>
    public List<T> Sent<T>(string route) =>
        [.. Requests.Where(r => r.Route == route).Select(r => JsonSerializer.Deserialize<T>(r.Body, JsonSerializerOptions.Web)!)];

    public int Count(string route) => Requests.Count(r => r.Route == route);

    public void On(string route, object answer) => _routes[route] = () => Task.FromResult(Json(HttpStatusCode.OK, answer));

    public void On(string route) => _routes[route] = () => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));

    public void Refuse(string route, HttpStatusCode status, string message = "Refused", string? code = null) =>
        _routes[route] = () => Task.FromResult(Json(status, new ErrorDto(message, code)));

    public void Unreachable(string route) => _routes[route] = () => throw new HttpRequestException("no connection");

    /// <summary>Holds the answer back until the test releases it.</summary>
    public Action<HttpStatusCode, object?> Hold(string route)
    {
        var answer = new TaskCompletionSource<HttpResponseMessage>();
        _routes[route] = () => answer.Task;
        return (status, body) => answer.SetResult(body is null ? new HttpResponseMessage(status) : Json(status, body));
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var route = $"{request.Method} {request.RequestUri!.AbsolutePath}";
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((route, body));
        return _routes.TryGetValue(route, out var answer)
            ? await answer().WaitAsync(cancellationToken)
            : Json(HttpStatusCode.NotFound, new ErrorDto($"no fake for {route}"));
    }

    private static HttpResponseMessage Json(HttpStatusCode status, object body) =>
        new(status) { Content = JsonContent.Create(body, body.GetType()) };
}

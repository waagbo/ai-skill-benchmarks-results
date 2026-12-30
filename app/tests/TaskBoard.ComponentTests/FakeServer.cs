using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

/// <summary>Stands in for the web server: answers what a test tells it to, and notes what the client sent.</summary>
public sealed class FakeServer : HttpMessageHandler
{
    private readonly Dictionary<string, Func<CancellationToken, Task<HttpResponseMessage>>> _answers = [];
    private readonly List<(string Request, string Body, Dictionary<string, string> Headers)> _requests = [];

    public FakeServer() => Get("api/auth/antiforgery", new AntiforgeryDto("token"));

    /// <summary>Every change the client sent, as "POST api/boards".</summary>
    public IReadOnlyList<string> Changes =>
        [.. _requests.Select(r => r.Request).Where(r => !r.StartsWith("GET "))];

    public JsonElement BodyOf(string request) =>
        JsonDocument.Parse(_requests.Last(r => r.Request == request).Body).RootElement;

    public int Count(string request) => _requests.ToArray().Count(r => r.Request == request);

    public IReadOnlyDictionary<string, string> HeadersOf(string request) =>
        _requests.ToArray().Last(r => r.Request == request).Headers;

    public void Get(string path, object body) => On("GET " + path, HttpStatusCode.OK, body);

    public void On(string request, HttpStatusCode status = HttpStatusCode.NoContent, object? body = null) =>
        _answers[request] = _ => Task.FromResult(Answer(status, body));

    public void Refuse(string request, HttpStatusCode status, string code, string message) =>
        On(request, status, new { code, detail = message });

    /// <summary>The server cannot be reached.</summary>
    public void Break(string request) =>
        _answers[request] = _ => throw new HttpRequestException("No connection.");

    /// <summary>The request waits until the test answers it, or the client gives up.</summary>
    public Held Hold(string request)
    {
        var held = new Held();
        _answers[request] = cancellation => held.Source.Task.WaitAsync(cancellation);
        return held;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var name = $"{request.Method} {request.RequestUri!.AbsolutePath.TrimStart('/')}";
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        _requests.Add((name, body, request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value))));
        return _answers.TryGetValue(name, out var answer)
            ? await answer(cancellationToken)
            : throw new InvalidOperationException($"The test has no answer for '{name}'.");
    }

    private static HttpResponseMessage Answer(HttpStatusCode status, object? body) => new(status)
    {
        Content = body is null ? null : JsonContent.Create(body, body.GetType()),
    };

    public sealed class Held
    {
        public TaskCompletionSource<HttpResponseMessage> Source { get; } = new();

        public void Answer(HttpStatusCode status = HttpStatusCode.NoContent, object? body = null) =>
            Source.SetResult(FakeServer.Answer(status, body));

        public void Refuse(HttpStatusCode status, string code, string message) =>
            Answer(status, new { code, detail = message });

        public void Fail() => Source.SetException(new HttpRequestException("No connection."));
    }
}

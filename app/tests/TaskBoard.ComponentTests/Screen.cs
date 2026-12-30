using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Services;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

/// <summary>Stands in for the server: answers what a test tells it to, and notes every request.</summary>
public sealed class FakeServer : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, Func<Task<HttpResponseMessage>>> _answers = new();

    public List<(string Call, string Body)> Requests { get; } = [];

    public IEnumerable<string> Calls => Requests.Select(r => r.Call);

    public T Sent<T>(string call) =>
        JsonSerializer.Deserialize<T>(Requests.Last(r => r.Call == call).Body, JsonSerializerOptions.Web)!;

    public void Answers(string call, object body) => _answers[call] = () => Task.FromResult(Json(HttpStatusCode.OK, body));

    public void Done(string call) => _answers[call] = () => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));

    public void Refuses(string call, HttpStatusCode status, string code, string message) =>
        _answers[call] = () => Task.FromResult(Json(status, new ErrorDto(code, message)));

    /// <summary>The connection fails.</summary>
    public void Unreachable(string call) => _answers[call] = () => throw new HttpRequestException("No connection.");

    /// <summary>The answer waits until the test gives it.</summary>
    public TaskCompletionSource Holds(string call, object? body = null)
    {
        var release = new TaskCompletionSource();
        _answers[call] = async () =>
        {
            await release.Task;
            return body is null ? new HttpResponseMessage(HttpStatusCode.NoContent) : Json(HttpStatusCode.OK, body);
        };
        return release;
    }

    /// <summary>The refusal waits until the test gives it.</summary>
    public TaskCompletionSource HoldsRefusal(string call, HttpStatusCode status, string code, string message)
    {
        var release = new TaskCompletionSource();
        _answers[call] = async () =>
        {
            await release.Task;
            return Json(status, new ErrorDto(code, message));
        };
        return release;
    }

    private static HttpResponseMessage Json(HttpStatusCode status, object body) =>
        new(status) { Content = JsonContent.Create(body, body.GetType()) };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var call = $"{request.Method} {request.RequestUri!.AbsolutePath}";
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        lock (Requests)
        {
            Requests.Add((call, body));
        }

        return _answers.TryGetValue(call, out var answer)
            ? await answer()
            : throw new InvalidOperationException($"The test has no answer for {call}.");
    }
}

/// <summary>Renders screens of the client against a <see cref="FakeServer"/>.</summary>
public abstract class ScreenTest : BunitContext
{
    // bUnit waits 1 second by default, which a loaded machine can miss. A passing test never waits this long.
    static ScreenTest() => DefaultWaitTimeout = TimeSpan.FromSeconds(15);

    protected ScreenTest()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddFluentUIComponents();
        Services.AddSingleton(new HttpClient(Server) { BaseAddress = new Uri("https://board.test/") });
        Services.AddBoardClient();
    }

    protected FakeServer Server { get; } = new();

    protected Bunit.TestDoubles.BunitNavigationManager Navigation => Services.GetRequiredService<Bunit.TestDoubles.BunitNavigationManager>();

    protected string Path => "/" + Navigation.ToBaseRelativePath(Navigation.Uri);
}

public static class Find
{
    public static AngleSharp.Dom.IElement TestId(this IRenderedComponent<Microsoft.AspNetCore.Components.IComponent> screen, string id) =>
        screen.Find($"[data-testid='{id}']");

    public static bool Has(this IRenderedComponent<Microsoft.AspNetCore.Components.IComponent> screen, string selector) =>
        screen.FindAll(selector).Count > 0;

    public static AngleSharp.Dom.IElement Button(this IRenderedComponent<Microsoft.AspNetCore.Components.IComponent> screen, string text) =>
        screen.FindAll("fluent-button, fluent-toggle-button").FirstOrDefault(b => b.TextContent.Trim() == text || b.GetAttribute("title") == text || b.GetAttribute("aria-label") == text)
        ?? throw new InvalidOperationException($"No button '{text}'. Buttons: {string.Join(" | ", screen.FindAll("fluent-button").Select(b => b.TextContent.Trim() + b.GetAttribute("title")))}");

    public static bool IsDisabled(this AngleSharp.Dom.IElement element) => element.HasAttribute("disabled");
}

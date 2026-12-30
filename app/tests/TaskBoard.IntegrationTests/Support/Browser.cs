using System.Net;
using System.Net.Http.Json;

namespace TaskBoard.IntegrationTests.Support;

/// <summary>Talks to the server the way the web client does: a cookie jar, and an anti-forgery token on changes.</summary>
public sealed class Browser : IDisposable
{
    public Browser(Uri baseAddress)
    {
        Cookies = new CookieContainer();
        Http = new HttpClient(new SocketsHttpHandler { CookieContainer = Cookies, AllowAutoRedirect = false })
        {
            BaseAddress = baseAddress,
        };
    }

    public CookieContainer Cookies { get; }

    /// <summary>Another browser holding a copy of this one's cookies, as they are now.</summary>
    public Browser Copy()
    {
        var copy = new Browser(Http.BaseAddress!);
        foreach (Cookie cookie in Cookies.GetCookies(Http.BaseAddress!))
        {
            copy.Cookies.Add(Http.BaseAddress!, new Cookie(cookie.Name, cookie.Value));
        }

        return copy;
    }

    /// <summary>For requests that must go out without an anti-forgery token.</summary>
    public HttpClient Http { get; }

    public Task<HttpResponseMessage> GetAsync(string path) => Http.GetAsync(path, TestContext.Current.CancellationToken);

    public Task<T?> GetJsonAsync<T>(string path) => Http.GetFromJsonAsync<T>(path, TestContext.Current.CancellationToken);

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        var cancel = TestContext.Current.CancellationToken;
        var token = await Http.GetFromJsonAsync<AntiforgeryToken>(ApiRoutes.AntiforgeryToken, cancel);
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add(token!.HeaderName, token.Token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await Http.SendAsync(request, cancel);
    }

    public Task<HttpResponseMessage> PostAsync(string path, object? body = null) => SendAsync(HttpMethod.Post, path, body);

    public void Dispose() => Http.Dispose();
}

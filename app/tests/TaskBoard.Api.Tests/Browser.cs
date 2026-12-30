using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Api;

namespace TaskBoard.Api.Tests;

/// <summary>One user's browser: it keeps cookies, and sends the anti-forgery token with changes.</summary>
public sealed class Browser : IDisposable
{
    public const string SeedPassword = "Passw0rd!";

    private readonly HttpClient _http;

    public Browser(Uri address, HttpMessageHandler? proxy = null)
    {
        var handler = proxy ?? new HttpClientHandler { CookieContainer = Cookies, AllowAutoRedirect = false };
        _http = new HttpClient(handler) { BaseAddress = address, Timeout = TimeSpan.FromSeconds(60) };
    }

    public CookieContainer Cookies { get; } = new();

    public HttpClient Http => _http;

    public static CancellationToken Cancel => TestContext.Current.CancellationToken;

    public async Task<string> TokenAsync()
    {
        var answer = await _http.GetFromJsonAsync<AntiforgeryTokenResponse>(ApiRoutes.AntiforgeryToken, Cancel);
        return answer!.Token;
    }

    /// <summary>Sends a change the way the client does: with a fresh anti-forgery token.</summary>
    public async Task<HttpResponseMessage> PostAsync(string route, object? body = null) =>
        await SendAsync(HttpMethod.Post, route, body, await TokenAsync());

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string route, object? body = null, string? token = null)
    {
        using var request = new HttpRequestMessage(method, route);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (token is not null)
        {
            request.Headers.Add(ApiRoutes.AntiforgeryHeader, token);
        }

        return await _http.SendAsync(request, Cancel);
    }

    public Task<HttpResponseMessage> GetAsync(string route) => _http.GetAsync(route, Cancel);

    public async Task<T> ReadAsync<T>(string route) => (await _http.GetFromJsonAsync<T>(route, Cancel))!;

    public Task<HttpResponseMessage> TrySignInAsync(string email, string password) =>
        PostAsync(ApiRoutes.SignIn, new SignInRequest(email, password));

    public async Task SignInAsync(string email)
    {
        var response = await TrySignInAsync(email, SeedPassword);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    public void Dispose() => _http.Dispose();
}

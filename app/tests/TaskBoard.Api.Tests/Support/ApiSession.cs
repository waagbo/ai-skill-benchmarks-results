using System.Net.Http.Json;
using TaskBoard.Contracts.Auth;

namespace TaskBoard.Api.Tests.Support;

/// <summary>Talks to the API as the client does: keeps cookies and sends an anti-forgery token with every write.</summary>
public sealed class ApiSession(HttpClient http)
{
    /// <summary>The raw client, for requests that deliberately skip the anti-forgery token.</summary>
    public HttpClient Http => http;

    public Task<HttpResponseMessage> SignInAsync(string email, string password = Seed.Password) =>
        PostAsync("/api/auth/login", new LoginRequest(email, password));

    public Task<HttpResponseMessage> GetAsync(string url) => http.GetAsync(url);

    public async Task<T> GetAsync<T>(string url) => (await http.GetFromJsonAsync<T>(url))!;

    public Task<HttpResponseMessage> PostAsync(string url, object? body = null) => SendAsync(HttpMethod.Post, url, body);

    public Task<HttpResponseMessage> PutAsync(string url, object? body = null) => SendAsync(HttpMethod.Put, url, body);

    public Task<HttpResponseMessage> DeleteAsync(string url) => SendAsync(HttpMethod.Delete, url, null);

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body)
    {
        var token = await GetAsync<AntiforgeryToken>("/api/auth/antiforgery");
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Add(AntiforgeryToken.HeaderName, token.Token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        return await http.SendAsync(request);
    }
}

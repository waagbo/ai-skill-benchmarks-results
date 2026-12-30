using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Components;

namespace TaskBoard.Client.Services;

public enum ApiStatus { Ok, Unauthorized, NotFound, Conflict, Invalid, TooManyRequests, Failed }

public record ApiResult(ApiStatus Status, string? Message = null)
{
    public bool Succeeded => Status == ApiStatus.Ok;
}

public sealed record ApiResult<T>(ApiStatus Status, T? Value = default, string? Message = null) : ApiResult(Status, Message);

/// <summary>The one way the client talks to the server. A lost session leads back to sign-in.</summary>
public sealed class ApiClient(HttpClient http, NavigationManager navigation)
{
    public Task<ApiResult<T>> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);

    public Task<ApiResult<T>> PostAsync<T>(string url, object? body = null) => SendAsync<T>(HttpMethod.Post, url, body);

    public Task<ApiResult<T>> PutAsync<T>(string url, object body) => SendAsync<T>(HttpMethod.Put, url, body);

    public async Task<ApiResult> PostAsync(string url, object? body = null) => await SendAsync<object>(HttpMethod.Post, url, body);

    public async Task<ApiResult> PutAsync(string url, object body) => await SendAsync<object>(HttpMethod.Put, url, body);

    public async Task<ApiResult> DeleteAsync(string url) => await SendAsync<object>(HttpMethod.Delete, url, null);

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body, body.GetType());
            }

            using var response = await http.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                var hasBody = response.StatusCode != HttpStatusCode.NoContent && typeof(T) != typeof(object);
                return new(ApiStatus.Ok, hasBody ? await response.Content.ReadFromJsonAsync<T>() : default);
            }

            var status = response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => ApiStatus.Unauthorized,
                HttpStatusCode.NotFound => ApiStatus.NotFound,
                HttpStatusCode.Conflict => ApiStatus.Conflict,
                HttpStatusCode.BadRequest => ApiStatus.Invalid,
                HttpStatusCode.TooManyRequests => ApiStatus.TooManyRequests,
                _ => ApiStatus.Failed,
            };
            var message = await ReadMessageAsync(response);

            // Sign-in handles its own 401.
            if (status == ApiStatus.Unauthorized && !url.EndsWith("/sign-in", StringComparison.Ordinal))
            {
                navigation.NavigateTo("sign-in");
            }

            return new(status, default, message ?? "Something went wrong. Please try again.");
        }
        catch (HttpRequestException)
        {
            return new(ApiStatus.Failed, default, "The server cannot be reached.");
        }
    }

    private static async Task<string?> ReadMessageAsync(HttpResponseMessage response)
    {
        if (response.Content.Headers.ContentType?.MediaType != "application/problem+json")
        {
            return null;
        }

        var problem = await response.Content.ReadFromJsonAsync<Problem>();
        return problem?.Errors?.SelectMany(error => error.Value).FirstOrDefault() ?? problem?.Detail;
    }

    private sealed record Problem(string? Detail, Dictionary<string, string[]>? Errors);
}

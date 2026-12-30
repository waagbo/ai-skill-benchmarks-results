using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared.Api;

namespace TaskBoard.Client.Services;

/// <summary>The client's only door to the server. It never throws for an answer or a lost connection.</summary>
public sealed class ApiClient(HttpClient http)
{
    private const string FailedMessage = "That did not work. Check your connection and try again.";

    // For a 404 without a reason: also the answer for a board that the user is no longer a member of.
    private const string GoneMessage = "It is not there any more, or you no longer have access to it.";

    /// <summary>Raised when the server says that nobody is signed in.</summary>
    public event Action? SignedOut;

    public Task<ApiResult<T>> GetAsync<T>(string route) =>
        SendAsync(
            new HttpRequestMessage(HttpMethod.Get, route),
            async content => await content.ReadFromJsonAsync<T>());

    /// <summary>
    /// The one way a screen changes data: sends the change with an anti-forgery token, then loads the
    /// screen's data again, also after a failure.
    /// </summary>
    public async Task<ApiResult> ChangeAsync(HttpMethod method, string route, object? body, Func<Task> reload)
    {
        var result = await SendChangeAsync(method, route, body);
        await reload();
        return result;
    }

    private async Task<ApiResult> SendChangeAsync(HttpMethod method, string route, object? body)
    {
        // A token belongs to who is signed in, so each change asks for its own.
        var token = await GetAsync<AntiforgeryTokenResponse>(ApiRoutes.AntiforgeryToken);
        if (!token.IsOk)
        {
            return token;
        }

        var request = new HttpRequestMessage(method, route);
        request.Headers.Add(ApiRoutes.AntiforgeryHeader, token.Value!.Token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        return await SendAsync<object>(request, _ => Task.FromResult<object?>(null));
    }

    private async Task<ApiResult<T>> SendAsync<T>(HttpRequestMessage request, Func<HttpContent, Task<T?>> read)
    {
        try
        {
            using (request)
            using (var response = await http.SendAsync(request))
            {
                if (response.IsSuccessStatusCode)
                {
                    return new ApiResult<T>(ApiStatus.Ok, await read(response.Content));
                }

                switch (response.StatusCode)
                {
                    case HttpStatusCode.Unauthorized:
                        SignedOut?.Invoke();
                        return new ApiResult<T>(ApiStatus.SignedOut);
                    case HttpStatusCode.NotFound:
                        return new ApiResult<T>(
                            ApiStatus.NotFound,
                            Message: await ReasonAsync(response.Content, GoneMessage));
                    case HttpStatusCode.BadRequest or HttpStatusCode.Forbidden:
                        return new ApiResult<T>(
                            ApiStatus.Refused, Message: await ReasonAsync(response.Content, FailedMessage));
                    case HttpStatusCode.Conflict:
                        return new ApiResult<T>(
                            ApiStatus.Conflict, Message: await ReasonAsync(response.Content, FailedMessage));
                    default:
                        return new ApiResult<T>(ApiStatus.Failed, Message: FailedMessage);
                }
            }
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException)
        {
            return new ApiResult<T>(ApiStatus.Failed, Message: FailedMessage);
        }
    }

    /// <summary>What the server's problem details say, if it sent any.</summary>
    private static async Task<string> ReasonAsync(HttpContent content, string otherwise)
    {
        try
        {
            return (await content.ReadFromJsonAsync<Problem>())?.Detail ?? otherwise;
        }
        catch (JsonException)
        {
            return otherwise;
        }
    }

    private sealed record Problem(string? Detail);
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared;

namespace TaskBoard.Client.Api;

/// <summary>Why a request did not do what it was sent for, with the message to show.</summary>
public sealed record ApiError(int Status, string Code, string Message);

public sealed record ApiResult<T>(T? Value, ApiError? Error);

/// <summary>
/// Every request of the client goes through here: the anti-forgery token, the 30 second limit, the errors in
/// words and the end of the session.
/// </summary>
public sealed class ApiClient(HttpClient http, TimeProvider time, SessionState session)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>How long a check for changes is waited for, so that the next one is not held up.</summary>
    public static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(4);

    /// <summary>How long loading again after a check is waited for.</summary>
    public static readonly TimeSpan ReloadTimeout = TimeSpan.FromSeconds(15);

    private string? _token;

    public Task<ApiResult<T>> GetAsync<T>(string url) => ReadAsync<T>(HttpMethod.Get, url, null);

    /// <summary>A read that the client makes by itself, which does not renew the session.</summary>
    public Task<ApiResult<T>> ReadByItselfAsync<T>(string url, TimeSpan limit) =>
        ReadAsync<T>(HttpMethod.Get, url, null, new(Automatic: true, limit));

    public Task<ApiError?> SendAsync(HttpMethod method, string url, object? body = null) =>
        SendAsync(method, url, body, default);

    public Task<ApiResult<T>> SendForAsync<T>(HttpMethod method, string url, object body) =>
        ReadAsync<T>(method, url, body);

    /// <summary>
    /// Tells the server that the person typed or clicked so long ago. It renews from that moment, so the request
    /// itself must not.
    /// </summary>
    public Task<ApiError?> RenewSessionAsync(TimeSpan ago) => SendAsync(
        HttpMethod.Post, "api/auth/renew", new RenewSessionRequest((int)ago.TotalSeconds), new(Automatic: true));

    private async Task<ApiError?> SendAsync(HttpMethod method, string url, object? body, Options options)
    {
        var (response, error) = await ExecuteAsync(method, url, body, options);
        response?.Dispose();
        return error;
    }

    /// <summary>A token belongs to the user who is signed in, so signing in and out needs a new one.</summary>
    public void ForgetToken() => _token = null;

    private readonly record struct Options(bool Automatic = false, TimeSpan? Limit = null);

    private async Task<ApiResult<T>> ReadAsync<T>(
        HttpMethod method, string url, object? body, Options options = default)
    {
        var (response, error) = await ExecuteAsync(method, url, body, options);
        if (response is null)
        {
            return new(default, error);
        }

        using (response)
        {
            try
            {
                return new(await response.Content.ReadFromJsonAsync<T>(), null);
            }
            catch (Exception exception) when (exception is JsonException or HttpRequestException)
            {
                return new(default, NoAnswer);
            }
        }
    }

    // Treated like any ended session: nothing is sent, and sign-in opens.
    private static ApiError SignedInAsSomeoneElse => new(
        (int)HttpStatusCode.Unauthorized, "", "Someone else signed in on this browser.");

    private static ApiError NoAnswer => new(
        0, ErrorCodes.Unavailable, "The server did not answer. Check your connection and try again.");

    private async Task<(HttpResponseMessage?, ApiError?)> ExecuteAsync(
        HttpMethod method, string url, object? body, Options options)
    {
        using var limit = new CancellationTokenSource(options.Limit ?? Timeout, time);
        try
        {
            // Read before the first send: another request can end the session while this one is on its way.
            var shown = session.User?.Id;
            var (response, error) = await SendOnceAsync(method, url, body, options.Automatic, shown, limit.Token);
            if (error?.Code == ErrorCodes.Antiforgery)
            {
                // Refused before it did anything, so it is safe to send again with a new token.
                ForgetToken();
                (response, error) = await SendOnceAsync(method, url, body, options.Automatic, shown, limit.Token);
            }

            if (error?.Status == (int)HttpStatusCode.Unauthorized && error.Code != ErrorCodes.InvalidLogin)
            {
                ForgetToken();
                session.End();
            }

            return (response, error);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or JsonException)
        {
            return (null, NoAnswer);
        }
    }

    private async Task<(HttpResponseMessage?, ApiError?)> SendOnceAsync(
        HttpMethod method, string url, object? body, bool automatic, Guid? shown, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        if (automatic)
        {
            request.Headers.Add(ApiHeaders.Automatic, "1");
        }

        // The server refuses the request when the cookie is no longer this user's.
        if (shown is { } expected)
        {
            request.Headers.Add(ApiHeaders.User, expected.ToString());
        }

        if (method != HttpMethod.Get)
        {
            if (_token is null)
            {
                using var ask = new HttpRequestMessage(HttpMethod.Get, "api/auth/antiforgery");
                ask.Headers.Add(ApiHeaders.Automatic, "1");
                using var answer = await http.SendAsync(ask, cancellation);
                answer.EnsureSuccessStatusCode();
                var token = (await answer.Content.ReadFromJsonAsync<AntiforgeryDto>(cancellation))!;

                // Another tab may have signed in as someone else, and the browser now sends their cookie.
                if (shown is { } user && token.UserId is { } actual && user != actual)
                {
                    return (null, SignedInAsSomeoneElse);
                }

                _token = token.Token;
            }

            request.Headers.Add(ApiHeaders.Antiforgery, _token);
        }

        var response = await http.SendAsync(request, cancellation);
        if (response.IsSuccessStatusCode)
        {
            return (response, null);
        }

        using (response)
        {
            return (null, await ErrorOfAsync(response, cancellation));
        }
    }

    private static async Task<ApiError> ErrorOfAsync(HttpResponseMessage response, CancellationToken cancellation)
    {
        var status = (int)response.StatusCode;
        var code = "";
        var message = "The server could not do that. Try again.";
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellation);
            if (problem.ValueKind == JsonValueKind.Object)
            {
                if (problem.TryGetProperty("code", out var c))
                {
                    code = c.GetString() ?? "";
                }

                // A message of our own has a code. Anything else is not written for users.
                if (code.Length > 0 && problem.TryGetProperty("detail", out var detail))
                {
                    message = detail.GetString() ?? message;
                }
            }
        }
        catch (JsonException)
        {
            // No problem details, such as an empty answer: the status is all there is.
        }

        return new(status, code, message);
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>Why a request did not do what was asked.</summary>
public sealed record Failure(string Message, HttpStatusCode? Status = null, string? Code = null);

public record Result(Failure? Failure)
{
    public bool Ok => Failure is null;
}

public sealed record Result<T>(T? Value, Failure? Failure) : Result(Failure);

/// <summary>
/// Every request to the server goes through here. It gives up after 30 seconds, sends the antiforgery token,
/// reports an ended session and turns every way of failing into a <see cref="Failure"/>.
/// </summary>
public sealed class Api(HttpClient http, TimeProvider clock)
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private const string SignInUrl = "api/session";

    private string? _token;

    public event Action? SessionEnded;

    /// <summary>The token belongs to who is signed in, so it is fetched again after that changes.</summary>
    public void ForgetToken() => _token = null;

    public Task<Result<T>> Get<T>(string url) => Send<T>(HttpMethod.Get, url, null);

    public async Task<Result> Post(string url, object? body = null) => await Send<object>(HttpMethod.Post, url, body);

    public Task<Result<T>> Post<T>(string url, object body) => Send<T>(HttpMethod.Post, url, body);

    public async Task<Result> Put(string url, object body) => await Send<object>(HttpMethod.Put, url, body);

    public async Task<Result> Delete(string url) => await Send<object>(HttpMethod.Delete, url, null);

    private async Task<Result<T>> Send<T>(HttpMethod method, string url, object? body)
    {
        using var patience = new CancellationTokenSource(Patience, clock);
        try
        {
            var response = await SendOnce(method, url, body, patience.Token);
            if (response.StatusCode == HttpStatusCode.BadRequest
                && (await Error(response, patience.Token))?.Code == ErrorCodes.Antiforgery)
            {
                ForgetToken();
                response = await SendOnce(method, url, body, patience.Token);
            }

            if (response.IsSuccessStatusCode)
            {
                return new(response.StatusCode == HttpStatusCode.NoContent
                    ? default
                    : await response.Content.ReadFromJsonAsync<T>(patience.Token), null);
            }

            // A 401 from signing in means wrong credentials, not an ended session.
            if (response.StatusCode == HttpStatusCode.Unauthorized && !(method == HttpMethod.Post && url == SignInUrl))
            {
                SessionEnded?.Invoke();
            }

            var error = await Error(response, patience.Token);
            return Failed<T>(error?.Message ?? "Something went wrong. Try again.", response.StatusCode, error?.Code);
        }
        catch (OperationCanceledException)
        {
            return Failed<T>("The server did not answer in time. Try again.");
        }
        catch (HttpRequestException)
        {
            return Failed<T>("The server cannot be reached. Try again.");
        }
        catch (JsonException)
        {
            return Failed<T>("Something went wrong. Try again.");
        }
    }

    private static Result<T> Failed<T>(string message, HttpStatusCode? status = null, string? code = null) =>
        new(default, new Failure(message, status, code));

    private async Task<HttpResponseMessage> SendOnce(HttpMethod method, string url, object? body, CancellationToken cancel)
    {
        var request = new HttpRequestMessage(method, url)
        {
            Content = body is null ? null : JsonContent.Create(body, body.GetType()),
        };
        if (method != HttpMethod.Get)
        {
            if (_token is null)
            {
                var answer = await http.GetAsync("api/antiforgery", cancel);
                if (!answer.IsSuccessStatusCode)
                {
                    return answer;
                }

                _token = (await answer.Content.ReadFromJsonAsync<AntiforgeryDto>(cancel))!.Token;
            }

            request.Headers.Add("X-XSRF-TOKEN", _token);
        }

        return await http.SendAsync(request, cancel);
    }

    private static async Task<ErrorDto?> Error(HttpResponseMessage response, CancellationToken cancel)
    {
        try
        {
            await response.Content.LoadIntoBufferAsync(cancel);
            return JsonSerializer.Deserialize<ErrorDto>(
                await response.Content.ReadAsStringAsync(cancel), JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

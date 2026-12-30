using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;
using TaskBoard.Contracts.Auth;

namespace TaskBoard.Client.Features.Auth;

/// <summary>
/// Sits under the one <see cref="HttpClient"/>, so features call the API without further ceremony: it adds the
/// anti-forgery token to state-changing requests and returns to the sign-in page when the API answers 401.
/// </summary>
public sealed class ApiHandler(Session session) : DelegatingHandler(new HttpClientHandler())
{
    private string? token;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get)
        {
            token ??= await FetchTokenAsync(request.RequestUri!, cancellationToken);
            request.Headers.Add(ApiHeaders.Antiforgery, token);
        }

        var response = await base.SendAsync(request, cancellationToken);

        // The token is tied to the signed-in User, and a 400 may mean that another tab has changed who that is.
        var path = request.RequestUri!.AbsolutePath;
        if (response.StatusCode == HttpStatusCode.BadRequest || path is "/api/auth/sign-in" or "/api/auth/sign-out")
        {
            token = null;
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            token = null;
            session.Set(null);
        }

        return response;
    }

    private async Task<string> FetchTokenAsync(Uri requestUri, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(requestUri, "/api/auth/antiforgery"));
        using var response = await base.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AntiforgeryTokenResponse>(cancellationToken))!.Token;
    }
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Api;

/// <summary>
/// Adds the anti-forgery token to state-changing requests, sends the User to sign-in when the session has ended and
/// passes on a Board request that found nothing.
/// </summary>
public sealed class ApiHandler(NavigationManager navigation, BoardNotFoundSignal boardNotFound) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get && request.Method != HttpMethod.Head)
        {
            // Fetched every time: a token is bound to who is signed in, which another tab may have changed.
            using var tokenRequest = new HttpRequestMessage(HttpMethod.Get, new Uri(request.RequestUri!, "/api/session/antiforgery"));
            using var tokenResponse = await base.SendAsync(tokenRequest, cancellationToken);
            await tokenResponse.EnsureSucceededAsync();
            var token = await tokenResponse.Content.ReadFromJsonAsync<AntiforgeryToken>(cancellationToken);
            request.Headers.Add(AntiforgeryToken.HeaderName, token!.Token);
        }

        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized
            && !request.RequestUri!.AbsolutePath.StartsWith("/api/session", StringComparison.Ordinal))
        {
            navigation.NavigateTo("login", forceLoad: true);
        }

        boardNotFound.Check(request, response);
        return response;
    }
}

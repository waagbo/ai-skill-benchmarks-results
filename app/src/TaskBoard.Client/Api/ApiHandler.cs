using System.Net;
using Microsoft.AspNetCore.Components;
using TaskBoard.Shared;

namespace TaskBoard.Client.Api;

/// <summary>
/// Sends the anti-forgery header, and goes to sign-in when the session has ended (signed out in another tab,
/// or expired). Callers never see that 401.
/// </summary>
public sealed class ApiHandler(NavigationManager navigation) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        request.Headers.Add(ApiHeaders.AntiForgery, ApiHeaders.AntiForgeryValue);
        var response = await base.SendAsync(request, cancel);

        // The session requests answer 401 as part of their normal work.
        if (response.StatusCode == HttpStatusCode.Unauthorized
            && !request.RequestUri!.AbsolutePath.EndsWith("/api/session"))
        {
            navigation.NavigateTo("sign-in", forceLoad: true);
            await Task.Delay(Timeout.Infinite, cancel); // The page is reloading: the caller must not carry on.
        }

        return response;
    }
}

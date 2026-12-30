using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using TaskBoard.Shared;

namespace TaskBoard.Client.Api;

/// <summary>
/// Sends the anti-forgery header, and goes to sign-in when the session has ended (signed out in another tab,
/// or expired). Callers never see that 401. Nor do they see the 404 of a whole Board that the User has lost
/// while having it open (removed as a Member, or the Board deleted): the page is reloaded and says so.
/// </summary>
public sealed partial class ApiHandler(NavigationManager navigation) : DelegatingHandler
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

        // Something on a Board is not there. That may be one Card, say, which is for the caller to handle.
        if (response.StatusCode == HttpStatusCode.NotFound
            && BoardOfPath().Match(request.RequestUri!.AbsolutePath) is { Success: true } board
            && (await base.SendAsync(new(HttpMethod.Get, new Uri(request.RequestUri, board.Value)), cancel))
                .StatusCode == HttpStatusCode.NotFound)
        {
            navigation.Refresh(forceReload: true);
            await Task.Delay(Timeout.Infinite, cancel);
        }

        return response;
    }

    /// <summary>The Board's own path, in the path of something on it.</summary>
    [GeneratedRegex("^/api/boards/[^/]+(?=/)")]
    private static partial Regex BoardOfPath();
}

using System.Net;
using Microsoft.AspNetCore.Components;

namespace TaskBoard.Client.Services;

/// <summary>Goes to the sign-in page when the server says the session is over.</summary>
public sealed class SessionExpiredHandler(NavigationManager navigation) : DelegatingHandler(new HttpClientHandler())
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);
        var isAuthCall = request.RequestUri?.AbsolutePath.StartsWith("/api/auth/", StringComparison.Ordinal) == true;

        if (response.StatusCode == HttpStatusCode.Unauthorized && !isAuthCall)
        {
            // A full load drops everything the client still holds.
            navigation.NavigateTo("login", forceLoad: true);
        }

        return response;
    }
}

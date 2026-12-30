using System.Net;
using Microsoft.AspNetCore.Components;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>Marks requests as coming from this app and sends the user to sign in when the session has ended.</summary>
public sealed class ApiMessageHandler(NavigationManager navigation) : DelegatingHandler(new HttpClientHandler())
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Add(ApiHeaders.Csrf, "1");

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized
            && !request.RequestUri!.AbsolutePath.Contains("/api/auth/", StringComparison.Ordinal))
        {
            // A full load drops everything the signed-out user had in memory.
            var returnUrl = Uri.EscapeDataString("/" + navigation.ToBaseRelativePath(navigation.Uri));
            navigation.NavigateTo($"login?returnUrl={returnUrl}", forceLoad: true);
        }

        return response;
    }
}

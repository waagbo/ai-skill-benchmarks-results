using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.Client.Api;

/// <summary>
/// On every API request: adds the anti-forgery header, and reports an answer of 401
/// so that the visitor is sent to sign-in when the session has ended.
/// </summary>
public class ApiHandler(Action onUnauthorized) : DelegatingHandler(new HttpClientHandler())
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Add(Csrf.HeaderName, "1");
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            onUnauthorized();
        return response;
    }
}

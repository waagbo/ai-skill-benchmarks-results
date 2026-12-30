using System.Net;
using Microsoft.AspNetCore.Components;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Features.Auth;

/// <summary>Leads to the sign-in page when a request finds that the session has ended.</summary>
public sealed class SessionEndedHandler(NavigationManager navigation, HttpMessageHandler inner) : DelegatingHandler(inner)
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        var response = await base.SendAsync(request, cancel);
        var path = request.RequestUri!.AbsolutePath.TrimStart('/');
        // These two answer 401 to a visitor as a matter of course.
        if (response.StatusCode != HttpStatusCode.Unauthorized
            || path == ApiRoutes.SignIn.TrimStart('/')
            || path == ApiRoutes.CurrentUser.TrimStart('/'))
        {
            return response;
        }

        // Whatever was typed goes with the page, so the sign-in page has to say what happened. A sign-out is the
        // exception: the user wanted the session over, and nothing is lost.
        var ended = path == ApiRoutes.SignOut.TrimStart('/') ? null
            : request.Method == HttpMethod.Get ? SignInPage.SessionEnded
            : SignInPage.ChangeNotSaved;
        navigation.NavigateTo(ended is null ? "/login" : $"/login?ended={ended}", forceLoad: true);
        // The page is being replaced, so whoever asked must not carry on and report an error.
        await Task.Delay(Timeout.Infinite, cancel);
        return response;
    }
}

using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Shared;

/// <summary>Adds the anti-forgery token the server demands on every request that changes something.</summary>
public sealed class AntiforgeryHandler() : DelegatingHandler(new HttpClientHandler())
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        if (request.Method != HttpMethod.Get && request.Method != HttpMethod.Head)
        {
            // Fetched each time: a token belongs to whoever is signed in now, which another tab can change.
            using var ask = new HttpRequestMessage(HttpMethod.Get, new Uri(request.RequestUri!, ApiRoutes.AntiforgeryToken));
            using var answer = await base.SendAsync(ask, cancel);
            answer.EnsureSuccessStatusCode();
            var token = await answer.Content.ReadFromJsonAsync<AntiforgeryToken>(cancel);
            request.Headers.Add(token!.HeaderName, token.Token);
        }

        return await base.SendAsync(request, cancel);
    }
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class AccessTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    /// <summary>Takes the server's own route list, so that it also covers endpoints added later.</summary>
    [Fact]
    public async Task Every_API_request_except_sign_in_is_refused_when_signed_out()
    {
        var browser = app.CreateBrowser();
        var requests = app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api"))
            .SelectMany(endpoint =>
                (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET", "POST", "PUT", "DELETE"])
                    .Select(method => (Method: method, Path: FillIn(endpoint.RoutePattern.RawText!))))
            .Where(request => request is not ("POST", "/api/session"))
            .Append(("GET", "/api/no-such-thing"))
            .ToList();

        var notRefused = new List<string>();
        foreach (var (method, path) in requests)
        {
            var response = await browser.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), cancel);
            if (response.StatusCode != HttpStatusCode.Unauthorized)
                notRefused.Add($"{method} {path}: {(int)response.StatusCode}");
        }

        Assert.Contains(("DELETE", "/api/session"), requests);
        Assert.Empty(notRefused);
    }

    [Fact]
    public async Task A_change_without_the_anti_forgery_header_is_refused()
    {
        var user = await app.CreateUserAsync();
        var browser = await app.SignInAsync(user.Email);
        browser.DefaultRequestHeaders.Remove(ApiHeaders.AntiForgery);

        var signOut = await browser.DeleteAsync("/api/session", cancel);
        var signIn = await browser.PostAsJsonAsync("/api/session", new SignInRequest(user.Email, TaskBoardApp.Password), cancel);

        Assert.Equal(HttpStatusCode.BadRequest, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/session", cancel)).StatusCode);
    }

    [Fact]
    public async Task Outside_Development_the_cookie_is_HttpOnly_SameSite_and_Secure()
    {
        var user = await app.CreateUserAsync();

        var response = await app.CreateBrowser()
            .PostAsJsonAsync("/api/session", new SignInRequest(user.Email, TaskBoardApp.Password), cancel);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("; httponly", cookie);
        Assert.Contains("; samesite=strict", cookie);
        Assert.Contains("; secure", cookie);
        // Nothing in the body for a page script to keep: the cookie is the only credential.
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>(cancel);
        Assert.Equal(["email", "id", "name"], body!.Keys.Order());
    }

    // Any value does for a route parameter: the request has to be refused before it is looked at.
    private static string FillIn(string pattern) =>
        System.Text.RegularExpressions.Regex.Replace(pattern, @"\{[^}]*\}", "00000000-0000-0000-0000-000000000001");
}

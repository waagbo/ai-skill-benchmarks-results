using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class AntiforgeryTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Signing_in_without_a_token_is_refused()
    {
        var client = app.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/session/sign-in", new SignInRequest("alice@example.test", ClientExtensions.SeedPassword), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/session", Ct)).StatusCode);
    }

    [Fact]
    public async Task A_change_without_a_token_is_refused_and_changes_nothing()
    {
        var client = await app.SignedInClientAsync("alice@example.test");
        client.DefaultRequestHeaders.Remove(AntiforgeryToken.HeaderName);

        var response = await client.PostAsync("/api/session/sign-out", null, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/session", Ct)).StatusCode);
    }

    [Fact]
    public async Task A_token_from_before_signing_in_is_refused_afterwards()
    {
        var client = app.CreateClient();
        await client.UseFreshAntiforgeryTokenAsync();
        var signIn = await client.PostAsJsonAsync(
            "/api/session/sign-in", new SignInRequest("alice@example.test", ClientExtensions.SeedPassword), Ct);
        signIn.EnsureSuccessStatusCode();

        var response = await client.PostAsync("/api/session/sign-out", null, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

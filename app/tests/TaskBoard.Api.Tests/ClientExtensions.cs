using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Contracts;

namespace TaskBoard.Api.Tests;

public static class ClientExtensions
{
    public const string SeedPassword = "Passw0rd!";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>A client with its own cookies, signed in and ready to send state-changing requests.</summary>
    public static async Task<HttpClient> SignedInClientAsync(
        this WebApplicationFactory<Program> app, string email, string password = SeedPassword)
    {
        var client = app.CreateClient();
        (await client.SignInAsync(email, password)).EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>Signs in the way the client application does. The token is bound to the identity, so it is renewed.</summary>
    public static async Task<HttpResponseMessage> SignInAsync(this HttpClient client, string email, string password)
    {
        await client.UseFreshAntiforgeryTokenAsync();
        var response = await client.PostAsJsonAsync("/api/session/sign-in", new SignInRequest(email, password), Ct);
        await client.UseFreshAntiforgeryTokenAsync();
        return response;
    }

    public static async Task UseFreshAntiforgeryTokenAsync(this HttpClient client)
    {
        var token = await client.GetFromJsonAsync<AntiforgeryToken>("/api/session/antiforgery", Ct);
        client.DefaultRequestHeaders.Remove(AntiforgeryToken.HeaderName);
        client.DefaultRequestHeaders.Add(AntiforgeryToken.HeaderName, token!.Token);
    }

    /// <summary>The message of a refusal, as the client application shows it.</summary>
    public static async Task<string?> DetailAsync(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("detail").GetString();
}

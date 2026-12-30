using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

/// <summary>The real server, in memory, on a real database.</summary>
public sealed class App(string connectionString, string environment = "Development") : WebApplicationFactory<Program>
{
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:taskboard", connectionString);
    }

    /// <summary>A client without a sign-in, which sends the header the Blazor client sends.</summary>
    public HttpClient Anonymous()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(ApiHeaders.CsrfName, ApiHeaders.CsrfValue);
        return client;
    }

    public async Task<HttpClient> SignedInAs(string email)
    {
        var client = Anonymous();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, DevelopmentSeed.Password));
        response.EnsureSuccessStatusCode();
        return client;
    }
}

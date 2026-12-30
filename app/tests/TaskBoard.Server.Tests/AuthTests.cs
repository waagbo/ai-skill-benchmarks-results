using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Data.Tests;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

public class AuthTests(PostgresFixture postgres) : ServerTest(postgres)
{
    [Fact]
    public async Task Sign_in_ignores_the_case_of_the_address_and_sets_a_protected_cookie()
    {
        var client = App.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(" Alice@Example.TEST ", Password), Cancel);

        var user = await ReadAsync<CurrentUser>(response);
        Assert.Equal(("alice@example.test", "Alice Berg"), (user.Email, user.DisplayName));
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("TaskBoard.Auth=", cookie);
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Equal(user, await GetAsync<CurrentUser>(client, "/api/auth/me"));
    }

    [Theory]
    [InlineData("alice@example.test", "wrong")]
    [InlineData("nobody@example.test", Password)]
    public async Task Wrong_password_and_unknown_address_get_the_same_answer(string email, string password)
    {
        var response = await App.CreateClient()
            .PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Cancel);

        await AssertStatusAsync(HttpStatusCode.Unauthorized, response);
        Assert.Contains("Wrong email address or password", await response.Content.ReadAsStringAsync(Cancel));
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Five_wrong_passwords_block_sign_in_for_a_while()
    {
        var client = App.CreateClient();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("carol@example.test", "wrong"), Cancel);
        }

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest("carol@example.test", Password), Cancel);

        await AssertStatusAsync(HttpStatusCode.Unauthorized, response);
    }

    [Fact]
    public async Task Wrong_passwords_sent_at_the_same_time_block_sign_in_too()
    {
        var client = App.CreateClient();
        await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest("carol@example.test", "wrong"), Cancel)));

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest("carol@example.test", Password), Cancel);

        await AssertStatusAsync(HttpStatusCode.Unauthorized, response);
    }

    [Fact]
    public async Task Sign_out_ends_the_session()
    {
        await AssertStatusAsync(HttpStatusCode.NoContent, await Alice.PostAsync("/api/auth/logout", null, Cancel));

        await AssertStatusAsync(HttpStatusCode.Unauthorized, await Alice.GetAsync("/api/auth/me", Cancel));
        await AssertStatusAsync(HttpStatusCode.Unauthorized, await Alice.GetAsync(Url(), Cancel));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/login")]
    [InlineData("/boards/some-board")]
    public async Task The_client_is_served_without_signing_in(string path)
    {
        var response = await App.CreateClient().GetAsync(path, Cancel);

        await AssertStatusAsync(HttpStatusCode.OK, response);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/api")]
    [InlineData("/api/nothing")]
    [InlineData("/api/boards/not-an-id")]
    public async Task An_unknown_api_path_is_an_error_and_not_the_client(string path)
    {
        await AssertStatusAsync(HttpStatusCode.NotFound, await Alice.GetAsync(path, Cancel));
        await AssertStatusAsync(HttpStatusCode.Unauthorized, await App.CreateClient().GetAsync(path, Cancel));
    }

    [Fact]
    public async Task Only_development_gets_the_seed_data()
    {
        var connectionString = Postgres.NewConnectionString();
        await using var production = StartServer("Production", connectionString);
        _ = production.Services;

        await using var db = PostgresFixture.Connect(connectionString);
        Assert.False(await db.Users.AnyAsync(Cancel));
    }
}

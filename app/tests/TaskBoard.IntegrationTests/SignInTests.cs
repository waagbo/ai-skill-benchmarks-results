using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class SignInTests(AppFixture fixture)
{
    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), TestContext.Current.CancellationToken);

    [Fact]
    public async Task The_right_password_starts_a_session_with_a_protected_cookie()
    {
        var email = await fixture.CreateUserAsync();
        var client = AppFixture.Anonymous(fixture.App);

        var response = await LoginAsync(client, email, AppFixture.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me", TestContext.Current.CancellationToken);
        Assert.Equal(email, me!.Email);
    }

    // Failed attempts count against the account, so these tests never use the seeded users.
    // A shared account with a failed attempt can refuse one of two sign-ins that happen at the same moment.
    [Theory]
    [InlineData(null, "wrong")]
    [InlineData("nobody@example.test", "Passw0rd!")]
    [InlineData("", "")]
    public async Task A_wrong_password_or_unknown_email_is_refused(string? email, string password)
    {
        email ??= await fixture.CreateUserAsync();

        var response = await LoginAsync(AppFixture.Anonymous(fixture.App), email, password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_account_even_for_the_right_one()
    {
        var email = await fixture.CreateUserAsync();
        var client = AppFixture.Anonymous(fixture.App);

        for (var i = 0; i < 5; i++)
        {
            await LoginAsync(client, email, "wrong");
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, email, AppFixture.Password)).StatusCode);
    }

    [Fact]
    public async Task Too_many_sign_in_attempts_from_one_address_are_slowed_down()
    {
        await using var app = fixture.CreateApp(configure: host => host.UseSetting("Security:LoginRequestsPerMinute", "3"));
        var client = AppFixture.Anonymous(app);

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, "nobody@example.test", "x")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await LoginAsync(client, "nobody@example.test", "x")).StatusCode);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var client = await fixture.SignInAsync(await fixture.CreateUserAsync());

        var response = await client.PostAsync("/api/auth/logout", null, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/boards", TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task A_copy_of_the_cookie_stops_working_at_sign_out_and_other_sessions_go_on()
    {
        var email = await fixture.CreateUserAsync();
        var client = AppFixture.Anonymous(fixture.App);
        var login = await LoginAsync(client, email, AppFixture.Password);
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        var otherDevice = await fixture.SignInAsync(email);

        // Someone who copied the cookie, with a client that does not forget it when told to.
        var thief = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        thief.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.OK, (await thief.GetAsync("/api/boards", TestContext.Current.CancellationToken)).StatusCode);

        await client.PostAsync("/api/auth/logout", null, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await thief.GetAsync("/api/boards", TestContext.Current.CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await otherDevice.GetAsync("/api/boards", TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task A_cookie_issued_anew_is_still_the_same_session()
    {
        // Identity checks the user every half hour and then issues the cookie anew. Here it does so every time.
        await using var app = fixture.CreateApp(configure: host => host.ConfigureServices(services =>
            services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero)));
        var client = AppFixture.Anonymous(app);
        var login = await LoginAsync(client, await fixture.CreateUserAsync(), AppFixture.Password);
        var first = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        var thief = app.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        thief.DefaultRequestHeaders.Add("Cookie", first);

        var renewed = await client.GetAsync("/api/boards", TestContext.Current.CancellationToken);
        Assert.True(renewed.Headers.Contains("Set-Cookie"), "The cookie was not issued anew.");
        await client.PostAsync("/api/auth/logout", null, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await thief.GetAsync("/api/boards", TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task An_email_address_with_a_null_character_is_refused_without_an_error()
    {
        var response = await LoginAsync(AppFixture.Anonymous(fixture.App), "alice\0@example.test", AppFixture.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Adding_members_is_rate_limited_for_each_user()
    {
        await using var app = fixture.CreateApp(configure: host => host.UseSetting("Security:MemberAddsPerMinute", "2"));
        var owner = AppFixture.Anonymous(app);
        await LoginAsync(owner, await fixture.CreateUserAsync(), AppFixture.Password);
        var board = await TestBoard.CreateAsync(owner);
        Task<HttpResponseMessage> AddAsync() => owner.PostAsJsonAsync(
            $"{board.Url}/members", new AddMemberRequest("nobody@example.test"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, (await AddAsync()).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AddAsync()).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await AddAsync()).StatusCode);
    }

    [Fact]
    public async Task A_change_without_the_CSRF_header_is_refused()
    {
        var client = await fixture.AliceAsync();
        client.DefaultRequestHeaders.Remove(ApiHeaders.Csrf);
        var name = $"Forged {Guid.NewGuid()}";

        var response = await client.PostAsJsonAsync("/api/boards", new NameRequest(name), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await fixture.QueryAsync(db => db.Boards.AnyAsync(b => b.Name == name)));
    }

    [Fact]
    public async Task Responses_carry_the_security_headers()
    {
        var response = await AppFixture.Anonymous(fixture.App).GetAsync("/api/auth/me", TestContext.Current.CancellationToken);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Outside_Development_nothing_is_seeded_and_the_cookie_needs_HTTPS()
    {
        const string database = "production_like";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(fixture.ConnectionString(database)).Options;
        await using var db = new AppDbContext(options);
        // The migration step that a deployment runs before it starts the application.
        await db.Database.MigrateAsync(TestContext.Current.CancellationToken);

        await using (var app = fixture.CreateApp("Production", database))
        {
            var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
            client.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, "alice@example.test", AppFixture.Password)).StatusCode);
        }

        Assert.False(await db.Users.AnyAsync(TestContext.Current.CancellationToken));

        // With a user in place, the sign-in cookie must be marked for HTTPS only.
        await using (var app = fixture.CreateApp("Development", database))
        {
            _ = app.Server;
        }

        await using var production = fixture.CreateApp("Production", database);
        var https = production.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        https.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");
        var response = await LoginAsync(https, "alice@example.test", AppFixture.Password);
        Assert.Contains("secure", response.Headers.GetValues("Set-Cookie").Single(), StringComparison.OrdinalIgnoreCase);
    }
}

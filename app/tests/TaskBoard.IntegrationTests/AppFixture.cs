using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.AppHost;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

[assembly: AssemblyFixture(typeof(TaskBoard.IntegrationTests.AppFixture))]

namespace TaskBoard.IntegrationTests;

/// <summary>Starts the application once, with a throwaway PostgreSQL and no data volume.</summary>
public sealed class AppFixture : IAsyncLifetime
{
    public const string NoDataVolume = "--Postgres:UseDataVolume=false";
    public const string SeedPassword = "Passw0rd!";

    private DistributedApplication? _app;

    private DistributedApplication App => _app ?? throw new InvalidOperationException("The app has not started.");

    public async ValueTask InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<AppHostEntryPoint>(
            [NoDataVolume], timeout.Token);
        _app = await builder.BuildAsync(timeout.Token);
        await _app.StartAsync(timeout.Token);
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("web", timeout.Token);
    }

    /// <summary>A browser-like client with its own cookies that does not follow redirects.</summary>
    public HttpClient CreateClient() =>
        new(new HttpClientHandler { CookieContainer = new CookieContainer(), AllowAutoRedirect = false })
        {
            BaseAddress = App.GetEndpoint("web", "http"),
        };

    /// <summary>A client like the Blazor app: it keeps cookies and sends the CSRF header.</summary>
    public HttpClient CreateApiClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");
        return client;
    }

    public async Task<HttpClient> SignInAsync(string email, string password = SeedPassword)
    {
        var client = CreateApiClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(email, password), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>A board of its own, so that a test which changes things disturbs no other test.</summary>
    public async Task<BoardSummary> CreateBoardAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/boards", new CreateBoardRequest($"Test {Guid.NewGuid():N}"), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BoardSummary>(TestContext.Current.CancellationToken))!;
    }

    /// <returns>A new board and the ids of its lists, in order.</returns>
    public async Task<(Guid Board, IReadOnlyList<Guid> Lists)> CreateBoardWithListsAsync(
        HttpClient client, params string[] names)
    {
        var board = await CreateBoardAsync(client);
        var lists = new List<Guid>();
        foreach (var name in names)
        {
            var response = await client.PostAsJsonAsync(
                $"/api/boards/{board.Id}/lists", new ListNameRequest(name), TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
            lists.Add((await response.Content.ReadFromJsonAsync<ListDto>(TestContext.Current.CancellationToken))!.Id);
        }

        return (board.Id, lists);
    }

    public async Task<CardDto> AddCardAsync(HttpClient client, Guid listId, string title)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/lists/{listId}/cards", new AddCardRequest(title), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CardDto>(TestContext.Current.CancellationToken))!;
    }

    /// <summary>Direct database access, for arranging what the API cannot and for checking what it stored.</summary>
    public async Task<BoardDbContext> CreateDbContextAsync()
    {
        var connectionString = await App.GetConnectionStringAsync("taskboard", TestContext.Current.CancellationToken);
        return new BoardDbContext(new DbContextOptionsBuilder<BoardDbContext>().UseNpgsql(connectionString).Options);
    }

    /// <summary>
    /// A user of a test's own, with the seed password, so that changing them disturbs no other test.
    /// </summary>
    public async Task<AppUser> AddUserAsync(BoardDbContext db)
    {
        var email = $"test-{Guid.NewGuid():N}@example.test";
        var user = new AppUser
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = "Test User",
            SecurityStamp = Guid.NewGuid().ToString(),
            LockoutEnabled = true,
        };
        user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, SeedPassword);
        db.Users.Add(user);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return user;
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}

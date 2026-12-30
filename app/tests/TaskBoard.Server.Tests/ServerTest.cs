using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Data.Tests;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

/// <summary>
/// The real server on a new database of its own, which it migrates and seeds at startup as it does for a
/// developer. Each test has the three seeded users signed in.
/// </summary>
public abstract class ServerTest(PostgresFixture postgres) : IAsyncLifetime
{
    protected const string Password = "Passw0rd!";

    protected PostgresFixture Postgres { get; } = postgres;

    protected WebApplicationFactory<Program> App { get; private set; } = null!;

    protected string ConnectionString { get; } = postgres.NewConnectionString();

    /// <summary>Owner of the seeded board.</summary>
    protected HttpClient Alice { get; private set; } = null!;

    /// <summary>Member of the seeded board.</summary>
    protected HttpClient Bob { get; private set; } = null!;

    /// <summary>Member of no board.</summary>
    protected HttpClient Carol { get; private set; } = null!;

    /// <summary>The seeded board, "Website relaunch".</summary>
    protected Guid BoardId { get; private set; }

    protected static CancellationToken Cancel => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        App = StartServer("Development", ConnectionString);
        Alice = await SignInAsync("alice@example.test");
        Bob = await SignInAsync("bob@example.test");
        Carol = await SignInAsync("carol@example.test");
        BoardId = Assert.Single(await GetAsync<List<BoardSummary>>(Alice, "/api/boards")).Id;
    }

    public async ValueTask DisposeAsync() => await App.DisposeAsync();

    protected static WebApplicationFactory<Program> StartServer(string environment, string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            .UseEnvironment(environment)
            .UseSetting("ConnectionStrings:taskboard", connectionString)
            .UseSetting("Logging:LogLevel:Default", "Warning"));

    protected async Task<HttpClient> SignInAsync(string email)
    {
        var client = App.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password), Cancel);
        await AssertStatusAsync(HttpStatusCode.OK, response);
        return client;
    }

    /// <summary>A path below the seeded board.</summary>
    protected string Url(string path = "") => $"/api/boards/{BoardId}/{path}";

    protected static async Task<T> GetAsync<T>(HttpClient client, string url) =>
        await ReadAsync<T>(await client.GetAsync(url, Cancel));

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await DescribeAsync(response));
        return (await response.Content.ReadFromJsonAsync<T>(Cancel))!;
    }

    protected static async Task AssertStatusAsync(HttpStatusCode expected, HttpResponseMessage response) =>
        Assert.True(expected == response.StatusCode, $"Expected {(int)expected}. Got {await DescribeAsync(response)}");

    protected Task<BoardDetails> BoardAsync() => GetAsync<BoardDetails>(Alice, Url());

    protected async Task<ListDetails> ListAsync(string name) =>
        (await BoardAsync()).Lists.Single(l => l.Name == name);

    protected async Task<CardSummary> SummaryAsync(string title) =>
        (await BoardAsync()).Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    protected async Task<CardDetails> CardAsync(string title) =>
        await CardAsync((await SummaryAsync(title)).Id);

    protected Task<CardDetails> CardAsync(Guid id) => GetAsync<CardDetails>(Alice, Url($"cards/{id}"));

    /// <summary>The titles of the cards of a list, in order.</summary>
    protected async Task<IEnumerable<string>> TitlesAsync(string list) =>
        (await ListAsync(list)).Cards.Select(c => c.Title);

    protected async Task<Guid> UserIdAsync(string displayName) =>
        (await BoardAsync()).Members.Single(m => m.DisplayName == displayName).UserId;

    /// <summary>A save of the card as it is, to change with a <c>with</c> expression.</summary>
    protected static SaveCardRequest Unchanged(CardDetails card) => new(
        card.Version,
        card.Title,
        card.Description,
        card.ListId,
        card.DueDate,
        card.LabelIds,
        card.AssigneeIds,
        card.Checklist.Select(i => new ChecklistItemEdit(i.Id, i.Text, i.IsDone)).ToList());

    protected Task<HttpResponseMessage> SaveAsync(HttpClient client, Guid cardId, SaveCardRequest request) =>
        client.PutAsJsonAsync(Url($"cards/{cardId}"), request, Cancel);

    private static async Task<string> DescribeAsync(HttpResponseMessage response) =>
        $"{(int)response.StatusCode} from {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: "
        + await response.Content.ReadAsStringAsync(Cancel);
}

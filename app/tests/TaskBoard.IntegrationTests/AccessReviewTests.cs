using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

/// <summary>Findings of the access review, each reproduced.</summary>
public sealed class AccessReviewTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    /// <summary>Holds the board lock, as a change in progress would, until disposed.</summary>
    private static async Task<IAsyncDisposable> HoldBoardAsync(BoardApp app, Guid board, string? andThen = null)
    {
        var connection = new NpgsqlConnection(app.ConnectionString);
        await connection.OpenAsync(Ct);
        var transaction = await connection.BeginTransactionAsync(Ct);
        await using var command = new NpgsqlCommand($"""SELECT 1 FROM "Boards" WHERE "Id" = '{board}' FOR UPDATE; {andThen}""", connection, transaction);
        await command.ExecuteNonQueryAsync(Ct);
        return new Held(connection, transaction);
    }

    private sealed class Held(NpgsqlConnection connection, NpgsqlTransaction transaction) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await transaction.CommitAsync(Ct);
            await connection.DisposeAsync();
        }
    }

    [Theory]
    [InlineData("move")]
    [InlineData("rename")]
    public async Task A_list_change_that_waited_out_the_removal_of_its_author_is_refused(string change)
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();
        var bob = await app.SignedInAsync(Clients.Bob);
        var bobId = board.Members.Single(m => m.Name == "Bob Lind").UserId;
        var review = board.List("Review");

        Task<HttpResponseMessage> waiting;
        await using (await HoldBoardAsync(app, board.Id, $"""DELETE FROM "BoardMembers" WHERE "UserId" = '{bobId}'"""))
        {
            waiting = change == "move"
                ? bob.PostAsJsonAsync($"/api/lists/{review.Id}/move", new MoveListRequest(ListDirection.Left), Ct)
                : bob.PutAsJsonAsync($"/api/lists/{review.Id}", new ListNameRequest("Bob was here"), Ct);
            await Task.Delay(500, Ct); // let it pass the first check and reach the lock
        }

        Assert.Equal(HttpStatusCode.NotFound, (await waiting).StatusCode);
        Assert.Equal(board.Lists.Select(l => l.Name), (await alice.RelaunchAsync()).Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task Outsiders_are_refused_without_waiting_for_the_board_lock()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var board = await (await app.SignedInAsync(Clients.Alice)).RelaunchAsync();
        var carol = await app.SignedInAsync(Clients.Carol);
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var held = await HoldBoardAsync(app, board.Id);

        HttpResponseMessage[] responses =
        [
            await carol.DeleteAsync($"/api/boards/{board.Id}", patience.Token),
            await carol.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new ListNameRequest("x"), patience.Token),
            await carol.PostAsJsonAsync($"/api/boards/{board.Id}/labels", new CreateLabelRequest("x", LabelColor.Blue), patience.Token),
            await carol.PostAsJsonAsync($"/api/boards/{board.Id}/members", new AddMemberRequest(Clients.Carol, BoardRole.Editor), patience.Token),
            await carol.DeleteAsync($"/api/boards/{board.Id}/members/{board.Members[1].UserId}", patience.Token),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"direction":7}""")]
    public async Task A_list_move_needs_a_real_direction(string body)
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();

        var response = await alice.PostAsync($"/api/lists/{board.List("Review").Id}/move",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("Content ")]
    [InlineData("Con\u200Btent")]
    [InlineData("content\u00A0")]
    public async Task A_label_that_would_look_the_same_is_refused(string name)
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();

        var response = await alice.PostAsJsonAsync($"/api/boards/{board.Id}/labels", new CreateLabelRequest(name, LabelColor.Teal), Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    /// <summary>Blocks password checks for one password until released.</summary>
    private sealed class StallingHasher : IPasswordHasher<AppUser>
    {
        private readonly PasswordHasher<AppUser> _inner = new();
        public ManualResetEventSlim Release { get; } = new();

        public string HashPassword(AppUser user, string password) => _inner.HashPassword(user, password);

        public PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
        {
            if (providedPassword == "flood")
            {
                Release.Wait(TimeSpan.FromSeconds(30));
            }

            return _inner.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }

    [Fact]
    public async Task A_flood_of_guesses_at_one_address_does_not_stall_other_sign_ins()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var hasher = new StallingHasher();
        await using var stalling = app.WithWebHostBuilder(host => host.ConfigureTestServices(
            services => services.AddSingleton<IPasswordHasher<AppUser>>(hasher)));
        var client = stalling.CreateClient();
        client.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");
        var flood = Enumerable.Range(0, Environment.ProcessorCount * 2 + 4)
            .Select(_ => client.PostAsJsonAsync("/api/auth/login", new LoginRequest(Clients.Alice, "flood"), Ct))
            .ToList();
        await Task.Delay(1000, Ct);

        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(Clients.Bob, Clients.Password), patience.Token);

        hasher.Release.Set();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await Task.WhenAll(flood);
    }
}

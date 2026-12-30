using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

internal static class Races
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>
    /// Holds the board lock as another request would, makes a change under it, sends <paramref name="request"/>
    /// while the change is not yet committed, and commits once the request is waiting (or has not waited at all).
    /// </summary>
    public static async Task<HttpResponseMessage> WhileAnotherChangesTheBoardAsync(
        this AppFactory app, Guid boardId, Func<BoardDbContext, Task> change, Func<Task<HttpResponseMessage>> request)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        await using var transaction = await db.LockBoardAsync(boardId, Ct);
        await change(db);

        var pending = request();
        for (var i = 0; i < 250 && !pending.IsCompleted; i++)
        {
            var waiting = await app.QueryAsync(other => other.Database.SqlQuery<int>(
                    $"""SELECT count(*)::int AS "Value" FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'""")
                .SingleAsync(Ct));
            if (waiting > 0)
                break;
            await Task.Delay(20, Ct);
        }

        await transaction.CommitAsync(Ct);
        return await pending;
    }
}

public class ConcurrencyTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    public static TheoryData<string> Writes =>
    [
        "add card", "save card", "move card", "archive card", "restore card",
        "add list", "rename list", "move list", "remove list", "add label", "rename label",
    ];

    [Theory]
    [MemberData(nameof(Writes))]
    public async Task A_write_that_was_waiting_while_its_author_was_removed_changes_nothing(string write)
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var bob = await app.SignInAsync("bob@example.test");
        var seeded = await alice.SeededBoardAsync();
        await alice.PostAsJsonAsync($"/api/boards/{seeded.Id}/lists", new ListNameRequest("Empty"), Ct);
        var shelved = seeded.Card("Write the redirect map");
        await alice.PostAsJsonAsync($"/api/boards/{seeded.Id}/cards/{shelved.Id}/archive", new ArchiveCardRequest(shelved.Version), Ct);
        var board = await alice.BoardAsync(seeded.Id);
        var card = board.Card("Design the pricing page");
        var (review, empty) = (board.List("Review").Id, board.List("Empty").Id);
        var url = $"/api/boards/{board.Id}";
        var bobId = board.Members.Single(m => m.DisplayName == "Bob Lind").UserId;

        var response = await app.WhileAnotherChangesTheBoardAsync(
            board.Id,
            db => db.BoardMembers.Where(m => m.BoardId == board.Id && m.UserId == bobId).ExecuteDeleteAsync(Ct),
            () => write switch
            {
                "add card" => bob.PostAsJsonAsync($"{url}/lists/{review}/cards", new CreateCardRequest("Late"), Ct),
                "save card" => bob.SaveAsync(board, card, card.Unchanged() with { Title = "Late" }),
                "move card" => bob.PostAsJsonAsync($"{url}/cards/{card.Id}/move", new MoveCardRequest(review, 0, card.Version), Ct),
                "archive card" => bob.PostAsJsonAsync($"{url}/cards/{card.Id}/archive", new ArchiveCardRequest(card.Version), Ct),
                "restore card" => bob.PostAsJsonAsync($"{url}/cards/{shelved.Id}/restore", new RestoreCardRequest(null), Ct),
                "add list" => bob.PostAsJsonAsync($"{url}/lists", new ListNameRequest("Late"), Ct),
                "rename list" => bob.PutAsJsonAsync($"{url}/lists/{review}", new ListNameRequest("Late"), Ct),
                "move list" => bob.PostAsJsonAsync($"{url}/lists/{review}/move", new MoveListRequest(-1), Ct),
                "remove list" => bob.DeleteAsync($"{url}/lists/{empty}", Ct),
                "add label" => bob.PostAsJsonAsync($"{url}/labels", new CreateLabelRequest("Late", LabelColor.Teal), Ct),
                _ => bob.PutAsJsonAsync($"{url}/labels/{board.Labels[0].Id}", new RenameLabelRequest("Late"), Ct),
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var after = await alice.BoardAsync(board.Id);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize((board.Lists, board.Labels)),
            System.Text.Json.JsonSerializer.Serialize((after.Lists, after.Labels)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_member_change_that_was_waiting_while_the_board_was_deleted_changes_nothing(bool adding)
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var bobId = board.Members[1].UserId;

        var response = await app.WhileAnotherChangesTheBoardAsync(
            board.Id,
            db => db.Boards.Where(b => b.Id == board.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(b => b.DeletedAt, DateTimeOffset.UtcNow), Ct),
            () => adding
                ? alice.PostAsJsonAsync($"/api/boards/{board.Id}/members", new AddMemberRequest("carol@example.test"), Ct)
                : alice.DeleteAsync($"/api/boards/{board.Id}/members/{bobId}", Ct));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(2, await app.QueryAsync(db => db.BoardMembers.CountAsync(Ct)));
    }

    [Fact]
    public async Task Two_renames_of_a_label_at_once_leave_its_name_and_its_uniqueness_key_in_step()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var design = board.Labels.Single(l => l.Name == "Design").Id;

        await app.WhileAnotherChangesTheBoardAsync(
            board.Id,
            db => db.Labels.Where(l => l.Id == design).ExecuteUpdateAsync(
                set => set.SetProperty(l => l.Name, "Feature").SetProperty(l => l.NormalizedName, "FEATURE"), Ct),
            () => alice.PutAsJsonAsync($"/api/boards/{board.Id}/labels/{design}", new RenameLabelRequest("design"), Ct));

        var label = await app.QueryAsync(db => db.Labels.SingleAsync(l => l.Id == design, Ct));
        Assert.Equal(label.Name.ToUpperInvariant(), label.NormalizedName);
    }

    [Fact]
    public async Task Sign_in_attempts_made_at_the_same_moment_all_count_towards_the_lock()
    {
        await using var app = NewApp();
        var client = app.CreateClient();
        Task<HttpResponseMessage> Attempt(string password) =>
            client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", password), Ct);

        var burst = await Task.WhenAll(Enumerable.Range(0, 40).Select(n => Attempt($"wrong {n}")));
        var thenTheRightPassword = await Attempt("Passw0rd!");

        Assert.All(burst, r => Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode));
        Assert.Equal(HttpStatusCode.Unauthorized, thenTheRightPassword.StatusCode);
    }

    [Fact]
    public async Task Attempts_sent_with_the_accounts_own_old_session_cookie_all_count_too()
    {
        // A cookie older than the re-check interval makes authentication load the user before sign-in runs.
        await using var app = new AppFactory(postgres.NewDatabase(), configure: services =>
            services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero));
        var holder = await app.SignInAsync("alice@example.test");
        Task<HttpResponseMessage> Attempt(HttpClient client, string password) =>
            client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", password), Ct);

        await Task.WhenAll(Enumerable.Range(0, 40).Select(n => Attempt(holder, $"wrong {n}")));
        var thenTheRightPassword = await Attempt(app.CreateClient(), "Passw0rd!");

        Assert.Equal(HttpStatusCode.Unauthorized, thenTheRightPassword.StatusCode);
    }
}

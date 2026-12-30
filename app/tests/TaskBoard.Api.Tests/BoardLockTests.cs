using System.Net;
using System.Net.Http.Json;
using Npgsql;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests;

/// <summary>Changes to one Board are made one at a time, each all or nothing.</summary>
public sealed class BoardLockTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    /// <summary>
    /// Takes the server's own route list, so that it also covers endpoints added later. The test holds the Board as
    /// another change would, and ends the sender's Membership before letting go. A request that waits and only then
    /// reads finds no Member.
    /// </summary>
    [Fact]
    public async Task Every_change_to_a_Board_waits_for_the_one_before_it_reads_anything()
    {
        var (_, browser) = await app.SignInNewUserAsync();
        var changes = app.BoardChanges();

        var wrong = new List<string>();
        foreach (var change in changes)
        {
            var board = (await browser.CreateBoardAsync()).Id;
            await using var holder = await OpenAsync();
            await using var held = await holder.BeginTransactionAsync(cancel);
            await ExecuteAsync(holder, $"""SELECT 1 FROM "Boards" WHERE "Id" = '{board}' FOR NO KEY UPDATE""");

            var response = browser.SendAsync(change.On(board), cancel);
            if (!await WaitsForAsync(holder, response))
                wrong.Add($"{change}: answered {(int)(await response).StatusCode} without waiting");

            await ExecuteAsync(holder, $"""DELETE FROM "Memberships" WHERE "BoardId" = '{board}'""");
            await held.CommitAsync(cancel);
            var status = (await response).StatusCode;
            if (status != HttpStatusCode.NotFound)
                wrong.Add($"{change}: read before its turn, and answered {(int)status}");
        }

        // The route list is not empty: deleting the Board is among the changes.
        Assert.Contains(("DELETE", "/api/boards/{boardId:guid}/"), changes.Select(c => (c.Method, c.Route)));
        Assert.Empty(wrong);
    }

    [Fact]
    public async Task A_change_that_waits_while_its_sender_is_made_a_Viewer_is_refused()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var (editor, browser) = await app.SignInNewUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, editor);
        // The test holds the Board as the Owner's change of the role would.
        await using var holder = await OpenAsync();
        await using var held = await holder.BeginTransactionAsync(cancel);
        await ExecuteAsync(holder, $"""SELECT 1 FROM "Boards" WHERE "Id" = '{board}' FOR NO KEY UPDATE""");
        var adding = browser.PostAsJsonAsync($"/api/boards/{board}/lists", new AddListRequest("Too late"), cancel);
        Assert.True(await WaitsForAsync(holder, adding));

        await ExecuteAsync(holder, $"""
            UPDATE "Memberships" SET "Role" = 'Viewer' WHERE "BoardId" = '{board}' AND "UserId" = '{editor.Id}'
            """);
        await held.CommitAsync(cancel);

        Assert.Equal(HttpStatusCode.Forbidden, (await adding).StatusCode);
        Assert.Empty(await owner.GetListsAsync(board));
    }

    [Fact]
    public async Task A_change_that_fails_part_way_changes_nothing()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var member = await app.CreateUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, member);
        var card = await owner.AddCardAsync(board, (await owner.AddListAsync(board, "To do")).Id, "Theirs");
        (await owner.SaveCardAsync(board, card.Id, SaveCardRequest.From(card) with { AssigneeIds = [member.Id] }))
            .EnsureSuccessStatusCode();
        var assigned = await owner.GetCardAsync(board, card.Id);
        // The database fails the last write of a removal, after the Member's Cards have been unassigned.
        await using var connection = await OpenAsync();
        await ExecuteAsync(connection, $"""
            CREATE FUNCTION fail() RETURNS trigger LANGUAGE plpgsql AS 'BEGIN RAISE ''no removals today''; END';
            CREATE TRIGGER fail BEFORE DELETE ON "Memberships" FOR EACH ROW WHEN (OLD."BoardId" = '{board}')
                EXECUTE FUNCTION fail();
            """);

        var failure = await Assert.ThrowsAnyAsync<Exception>(
            () => owner.DeleteAsync($"/api/boards/{board}/members/{member.Id}", cancel));

        Assert.Contains("no removals today", failure.ToString());
        Assert.Equal(assigned, await owner.GetCardAsync(board, card.Id));
    }

    /// <summary>Whether the request comes to wait for the holder's transaction, rather than being answered.</summary>
    private async Task<bool> WaitsForAsync(NpgsqlConnection holder, Task request)
    {
        // Another connection: within a transaction, PostgreSQL does not renew what it tells about the others.
        await using var watcher = await OpenAsync();
        await using var waiting = new NpgsqlCommand(
            $"SELECT EXISTS (SELECT FROM pg_stat_activity WHERE {holder.ProcessID} = ANY(pg_blocking_pids(pid)))",
            watcher);
        while (!request.IsCompleted)
        {
            if ((bool)(await waiting.ExecuteScalarAsync(cancel))!)
                return true;
            await Task.Delay(10, cancel);
        }

        return false;
    }

    private async Task<NpgsqlConnection> OpenAsync()
    {
        var connection = new NpgsqlConnection(app.ConnectionString);
        await connection.OpenAsync(cancel);
        return connection;
    }

    private async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancel);
    }
}

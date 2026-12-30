using System.Net;
using System.Text.Json;
using Npgsql;
using TaskBoard.Contracts;
using TaskBoard.Rules;

namespace TaskBoard.Api.Tests;

/// <summary>
/// Changes to one Board take turns. Who may make one is decided when its turn comes, not when it was asked for.
/// </summary>
public sealed class WaitingChangeTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed record Setup(
        HttpClient Owner, HttpClient Member, Guid MemberId, Guid Board, ListView Full, ListView Empty,
        CardData Card, CardData Archived, LabelView Label);

    private static readonly Dictionary<string, Func<Setup, Task<HttpResponseMessage>>> Changes = new()
    {
        ["add a List"] = it => it.Member.PostListAsync(it.Board, "Too late"),
        ["rename a List"] = it => it.Member.RenameListAsync(it.Board, it.Full.Id, "Too late"),
        ["move a List"] = it => it.Member.MoveListAsync(it.Board, it.Full.Id, ListDirection.Right),
        ["remove a List"] = it => it.Member.DeleteListAsync(it.Board, it.Empty.Id),
        ["add a Card"] = it => it.Member.PostCardAsync(it.Board, it.Full.Id, "Too late"),
        ["save a Card"] = it => it.Member.PutCardAsync(it.Board, it.Card with { Title = "Too late" }),
        ["move a Card"] = it => it.Member.MoveCardAsync(it.Board, it.Card.Id, it.Empty.Id, before: null),
        ["archive a Card"] = it => it.Member.ArchiveCardAsync(it.Board, it.Card.Id),
        ["restore a Card"] = it => it.Member.RestoreCardAsync(it.Board, it.Archived.Id),
        ["add a Label"] = it => it.Member.PostLabelAsync(it.Board, "Too late"),
        ["rename a Label"] = it => it.Member.RenameLabelAsync(it.Board, it.Label.Id, "Too late"),
    };

    public static TheoryData<string> ChangeNames => [.. Changes.Keys];

    [Theory]
    [MemberData(nameof(ChangeNames))]
    public async Task A_Member_removed_while_their_change_waits_does_not_make_it(string change)
    {
        var setup = await SetUpAsync();
        var before = await ContentAsync(setup);

        await using var held = await HeldBoard.HoldAsync(app.ConnectionString, setup.Board);
        var removal = setup.Owner.DeleteMemberAsync(setup.Board, setup.MemberId);
        await held.UntilWaitingAsync(1);
        var waiting = Changes[change](setup);
        await held.UntilWaitingAsync(2);
        await held.ReleaseAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await removal).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await waiting).StatusCode);
        Assert.Equal(before, await ContentAsync(setup));
    }

    [Fact]
    public async Task A_change_that_waits_while_its_Board_is_deleted_is_not_made()
    {
        var setup = await SetUpAsync();

        await using var held = await HeldBoard.HoldAsync(app.ConnectionString, setup.Board);
        var deletion = setup.Owner.DeleteBoardAsync(setup.Board);
        await held.UntilWaitingAsync(1);
        var waiting = Changes["add a Card"](setup);
        await held.UntilWaitingAsync(2);
        await held.ReleaseAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await deletion).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await waiting).StatusCode);
    }

    private async Task<Setup> SetUpAsync()
    {
        var owner = await app.SignedInClientAsync(await app.CreateUserAsync());
        var email = await app.CreateUserAsync();
        var (board, lists) = await owner.CreateBoardWithListsAsync("Full", "Empty");
        var member = await owner.AddMemberAsync(board, email);
        var card = await owner.AddCardAsync(board, lists[0].Id, "Stays");
        var archived = await owner.AddCardAsync(board, lists[0].Id, "Archived");
        (await owner.ArchiveCardAsync(board, archived.Id)).EnsureSuccessStatusCode();
        var label = await owner.AddLabelAsync(board, "Urgent");
        return new Setup(
            owner, await app.SignedInClientAsync(email), member.UserId, board, lists[0], lists[1], card, archived,
            label);
    }

    /// <summary>Everything a change could have touched, as the Owner reads it.</summary>
    private static async Task<string> ContentAsync(Setup setup)
    {
        var view = await setup.Owner.GetBoardAsync(setup.Board);
        var archived = await setup.Owner.ArchivedCardsAsync(setup.Board);
        return JsonSerializer.Serialize(new { view.Lists, view.Cards, view.Labels, archived });
    }

    /// <summary>
    /// Holds one Board's row, as a change in progress does, so that a test can line requests up behind it.
    /// </summary>
    private sealed class HeldBoard : IAsyncDisposable
    {
        private readonly NpgsqlConnection holder;
        private readonly NpgsqlConnection observer;
        private readonly NpgsqlTransaction transaction;

        private HeldBoard(NpgsqlConnection holder, NpgsqlConnection observer, NpgsqlTransaction transaction) =>
            (this.holder, this.observer, this.transaction) = (holder, observer, transaction);

        public static async Task<HeldBoard> HoldAsync(string connectionString, Guid boardId)
        {
            var holder = new NpgsqlConnection(connectionString);
            var observer = new NpgsqlConnection(connectionString);
            await holder.OpenAsync(Ct);
            await observer.OpenAsync(Ct);
            var transaction = await holder.BeginTransactionAsync(Ct);
            await using var command = new NpgsqlCommand(
                """SELECT 1 FROM "Boards" WHERE "Id" = $1 FOR NO KEY UPDATE""", holder, transaction)
            {
                Parameters = { new() { Value = boardId } },
            };
            await command.ExecuteNonQueryAsync(Ct);
            return new HeldBoard(holder, observer, transaction);
        }

        /// <summary>Waits until this many requests are queued behind the row, directly or behind each other.</summary>
        public async Task UntilWaitingAsync(int requests)
        {
            await using var command = new NpgsqlCommand(
                """
                WITH RECURSIVE waiting AS (
                    SELECT pid FROM pg_stat_activity WHERE $1 = ANY(pg_blocking_pids(pid))
                    UNION
                    SELECT later.pid FROM pg_stat_activity later
                    JOIN waiting ON waiting.pid = ANY(pg_blocking_pids(later.pid))
                )
                SELECT count(*) FROM waiting
                """, observer)
            {
                Parameters = { new() { Value = holder.ProcessID } },
            };
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(Ct);
            deadline.CancelAfter(TimeSpan.FromSeconds(10));
            while ((long)(await command.ExecuteScalarAsync(deadline.Token))! < requests)
            {
                await Task.Delay(20, deadline.Token);
            }
        }

        public Task ReleaseAsync() => transaction.CommitAsync(Ct);

        public async ValueTask DisposeAsync()
        {
            await transaction.DisposeAsync();
            await holder.DisposeAsync();
            await observer.DisposeAsync();
        }
    }
}

using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

/// <summary>The drags that the board shows while the server has not answered, or no later board is there.</summary>
public class PendingMovesTests
{
    private static readonly Guid ToDo = Guid.NewGuid();
    private static readonly Guid Done = Guid.NewGuid();
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();

    [Fact]
    public void A_move_shows_before_the_server_has_answered()
    {
        var screen = new Screen();

        screen.Moves.Add(A, Done, null);

        Assert.Equal("B/A", screen.Shown);
        Assert.True(screen.Moves.IsWaiting);
        Assert.Equal(("A", new MoveCardRequest(1, Done, null)), (screen.Sent[0].Move.Title, screen.Sent[0].Move.Request));
    }

    [Fact]
    public void A_drop_where_the_card_is_sends_nothing()
    {
        var screen = new Screen();

        screen.Moves.Add(A, ToDo, null);

        Assert.Empty(screen.Sent);
        Assert.False(screen.Moves.IsWaiting);
    }

    [Fact]
    public async Task Moves_are_sent_one_after_another_each_with_the_version_the_one_before_gives()
    {
        var screen = new Screen();
        screen.Moves.Add(A, Done, null);
        screen.Moves.Add(A, ToDo, B);
        Assert.Equal("BA/", screen.Shown);
        Assert.Single(screen.Sent);

        screen.NextLoad = Board("B", "A", versionOfA: 2);
        await screen.AnswerAsync(0, made: true);
        await screen.SentAsync(2);

        Assert.Equal(new MoveCardRequest(2, ToDo, B), screen.Sent[1].Move.Request);
        Assert.Equal("BA/", screen.Shown);
    }

    [Fact]
    public async Task After_a_failure_the_waiting_moves_are_dropped_unsent()
    {
        var screen = new Screen();
        screen.Moves.Add(A, Done, null);
        screen.Moves.Add(B, Done, null);
        var answered = screen.Moves.AnsweredAsync();

        await screen.AnswerAsync(0, made: false);

        Assert.False(await answered);
        Assert.Single(screen.Sent);
        Assert.Equal("AB/", screen.Shown);
        Assert.False(screen.Moves.IsWaiting);
        // The screen could tell while it still had the failure in hand.
        Assert.True(screen.LaterWaited);
    }

    [Fact]
    public async Task A_failure_leaves_an_earlier_move_on_show_that_no_load_has_brought()
    {
        var screen = new Screen();
        screen.Moves.Add(A, Done, null);
        await screen.AnswerAsync(0, made: true);
        screen.Moves.Add(B, Done, null);

        await screen.AnswerAsync(1, made: false);
        await screen.Moves.AnsweredAsync();

        Assert.Equal("B/A", screen.Shown);
        Assert.False(screen.LaterWaited);
    }

    [Fact]
    public async Task A_move_that_was_made_stays_on_show_until_a_board_is_loaded()
    {
        var screen = new Screen();
        screen.Moves.Add(A, Done, null);
        var answered = screen.Moves.AnsweredAsync();

        // The load after the answer fails, or a later one overtakes it: the board is the old one.
        await screen.AnswerAsync(0, made: true);

        Assert.True(await answered);
        Assert.False(screen.Moves.IsWaiting);
        Assert.Equal("B/A", screen.Shown);
        screen.Moves.Add(A, ToDo, null);
        await screen.SentAsync(2);
        Assert.Equal(2, screen.Sent[1].Move.Request.Version);
    }

    [Fact]
    public async Task A_board_loaded_after_the_answer_is_shown_as_it_is()
    {
        var screen = new Screen();
        screen.Moves.Add(A, Done, null);
        // Someone else has moved the card back since.
        screen.NextLoad = Board("AB", "", versionOfA: 3);

        await screen.AnswerAsync(0, made: true);
        await screen.Moves.AnsweredAsync();

        Assert.Equal("AB/", screen.Shown);
    }

    [Fact]
    public async Task A_board_loaded_before_the_answer_still_gets_the_move()
    {
        var screen = new Screen();
        screen.Moves.Add(A, Done, null);
        screen.Loaded = Board("AB", "");
        Assert.Equal("B/A", screen.Shown);

        await screen.AnswerAsync(0, made: true);
        await screen.Moves.AnsweredAsync();

        Assert.Equal("B/A", screen.Shown);
    }

    private static BoardDetails Board(string toDo, string done, int versionOfA = 1)
    {
        ListSummary List(Guid id, string name, string titles) => new(
            id, name,
            [
                .. titles.Select(title => new CardSummary(
                    title == 'A' ? A : B, title == 'A' ? versionOfA : 1, title.ToString(), "", [], null, null, [])),
            ]);

        return new(Guid.Empty, "A board", BoardRole.Member, [], [], [List(ToDo, "To do", toDo), List(Done, "Done", done)]);
    }

    /// <summary>A board's screen and its server: the test says when each move is answered, and how.</summary>
    private sealed class Screen
    {
        public Screen() => Moves = new(() => Loaded, LoadAsync, SendAsync, () => { });

        public PendingMoves Moves { get; }

        public BoardDetails Loaded { get; set; } = Board("AB", "");

        /// <summary>What the next load brings. Null when it brings nothing.</summary>
        public BoardDetails? NextLoad { get; set; }

        public List<(PendingMove Move, TaskCompletionSource<bool> Answer)> Sent { get; } = [];

        /// <summary>Whether moves waited behind the last one that failed.</summary>
        public bool LaterWaited { get; private set; }

        public string Shown => string.Join(
            '/', Moves.Shown(Loaded).Lists.Select(list => string.Concat(list.Cards.Select(card => card.Title))));

        public async Task AnswerAsync(int sent, bool made)
        {
            await SentAsync(sent + 1);
            Sent[sent].Answer.SetResult(made);
        }

        public async Task SentAsync(int count)
        {
            while (Sent.Count < count)
            {
                TestContext.Current.CancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
            }
        }

        private Task LoadAsync()
        {
            Loaded = NextLoad ?? Loaded;
            NextLoad = null;
            return Task.CompletedTask;
        }

        private async Task<bool> SendAsync(PendingMove move, Func<Task> load)
        {
            var answer = new TaskCompletionSource<bool>();
            Sent.Add((move, answer));
            var made = await answer.Task;
            await load();
            if (!made)
            {
                LaterWaited = Moves.IsWaiting;
            }

            return made;
        }
    }
}

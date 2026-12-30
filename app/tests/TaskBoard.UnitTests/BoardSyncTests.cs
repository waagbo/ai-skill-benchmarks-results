using System.Net;
using TaskBoard.Client.State;

namespace TaskBoard.UnitTests;

public sealed class BoardSyncTests
{
    [Theory]
    [InlineData(HttpStatusCode.OK, 7L, 7L, CheckOutcome.UpToDate)]
    [InlineData(HttpStatusCode.OK, 8L, 7L, CheckOutcome.Fetch)]
    [InlineData(HttpStatusCode.OK, 6L, 7L, CheckOutcome.Fetch)] // the database was put back
    [InlineData(HttpStatusCode.OK, 7L, null, CheckOutcome.Fetch)] // nothing on screen yet
    [InlineData(HttpStatusCode.NotFound, null, 7L, CheckOutcome.Gone)]
    [InlineData(HttpStatusCode.Unauthorized, null, 7L, CheckOutcome.SignedOut)]
    [InlineData((HttpStatusCode)0, null, 7L, CheckOutcome.NoAnswer)]
    [InlineData(HttpStatusCode.BadGateway, null, 7L, CheckOutcome.NoAnswer)]
    [InlineData(HttpStatusCode.InternalServerError, null, 7L, CheckOutcome.NoAnswer)]
    public void A_check_says_what_to_do(HttpStatusCode status, long? revision, long? shown, CheckOutcome outcome) =>
        Assert.Equal(outcome, BoardSync.Read(status, revision, shown));

    [Fact]
    public void A_late_answer_never_replaces_a_newer_board()
    {
        var sync = new BoardSync();
        var first = sync.Ask();
        var second = sync.Ask();

        Assert.True(sync.Accepts(second, busy: false));
        Assert.False(sync.Accepts(first, busy: false));
    }

    [Fact]
    public void Answers_underway_when_the_user_moves_a_card_are_dropped()
    {
        var sync = new BoardSync();
        var underway = sync.Ask();

        sync.Overtake();

        Assert.False(sync.Accepts(underway, busy: false));
        Assert.True(sync.Accepts(sync.Ask(), busy: false));
    }

    [Fact]
    public void Nothing_is_replaced_while_the_user_is_dragging()
    {
        var sync = new BoardSync();
        var ticket = sync.Ask();

        Assert.False(sync.Accepts(ticket, busy: true));
    }

    [Fact]
    public async Task Open_windows_are_brought_up_to_date_until_they_close()
    {
        var followers = new Followers();
        var (first, second) = (0, 0);
        using var stays = followers.Follow(() => { first++; return Task.FromResult(true); });
        var closes = followers.Follow(() => { second++; return Task.FromResult(false); });

        Assert.False(await followers.RefreshAsync()); // one of them did not get through: ask again
        closes.Dispose();
        Assert.True(await followers.RefreshAsync());

        Assert.Equal((2, 1), (first, second));
    }
}

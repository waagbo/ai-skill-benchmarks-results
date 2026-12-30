using System.Net;
using TaskBoard.Client.Services;
using TaskBoard.Client.State;

namespace TaskBoard.UnitTests;

public sealed class BoardActionsTests
{
    private readonly List<string?> _reloads = [];
    private readonly List<string> _offers = [];

    private Task<string?> RunAsync(HttpStatusCode status, string? error) =>
        Actions().RunAsync(Task.FromResult(new ApiResult<Nothing>(null, status, error)));

    private bool _answered = true; // whether the server answers when the board is fetched again

    private BoardActions Actions() =>
        new(notice => { _reloads.Add(notice); return Task.FromResult(_answered); }, _offers.Add);

    // Otherwise the form would close, and nothing has yet taken the text from it.
    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.Conflict)]
    public async Task A_refused_form_stays_open_when_the_board_cannot_be_fetched(HttpStatusCode status)
    {
        _answered = false;

        Assert.Equal("Why not", await RunAsync(status, "Why not"));
    }

    [Fact]
    public async Task A_refused_card_change_offers_a_reload_and_leaves_the_screen_alone()
    {
        await Actions().RunCardChangeAsync(Task.FromResult(new ApiResult<Nothing>(null, HttpStatusCode.Conflict, "changed")));

        Assert.Equal(["changed"], _offers);
        Assert.Empty(_reloads);
    }

    [Fact]
    public async Task A_change_that_worked_reloads_the_board()
    {
        Assert.Null(await RunAsync(HttpStatusCode.OK, null));
        Assert.Equal([null], _reloads);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task A_board_that_moved_on_is_reloaded_with_the_message(HttpStatusCode status)
    {
        Assert.Null(await RunAsync(status, "why"));
        Assert.Equal(["why"], _reloads);
    }

    [Fact]
    public async Task Other_failures_stay_with_the_form()
    {
        Assert.Equal("why", await RunAsync(HttpStatusCode.BadRequest, "why"));
        Assert.Empty(_reloads);
    }
}

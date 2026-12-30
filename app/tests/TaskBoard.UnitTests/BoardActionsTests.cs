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

    private BoardActions Actions() =>
        new(notice => { _reloads.Add(notice); return Task.CompletedTask; }, _offers.Add);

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

using System.Data.Common;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class ConsistentReadTests(AppFixture app)
{
    [Fact]
    public async Task A_board_read_does_not_mix_in_a_move_made_while_it_runs()
    {
        var writer = await app.SignInAsync(AppFixture.Alice);
        var board = await writer.CreateBoardAsync("Snapshot");
        var todo = await writer.AddListAsync(board.Id, "Todo");
        var done = await writer.AddListAsync(board.Id, "Done");
        var card = await writer.AddCardAsync(board.Id, todo, "a");

        var between = new RunBeforeCardDetails(async () =>
            (await writer.MoveAsync(board.Id, card, done, null)).EnsureSuccessStatusCode());
        using var paused = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(between))));
        var reader = await paused.SignInAsync(AppFixture.Alice);

        var seen = await reader.BoardAsync(board.Id);

        Assert.True(between.Ran);
        // The old place must come with the old version, or a later save would undo the move.
        Assert.Equal(card.Version, seen.Lists.Single(l => l.Id == todo).Cards.Single().Version);
    }

    /// <summary>Lets something happen between reading the card places and reading the cards.</summary>
    private sealed class RunBeforeCardDetails(Func<Task> action) : DbCommandInterceptor
    {
        public bool Ran { get; private set; }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (!Ran && command.CommandText.Contains("= ANY", StringComparison.Ordinal))
            {
                Ran = true;
                await action();
            }

            return result;
        }
    }
}

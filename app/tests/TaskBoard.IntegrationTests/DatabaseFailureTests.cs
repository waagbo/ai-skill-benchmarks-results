using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

/// <summary>Has its own database, because it stops it.</summary>
public class DatabaseFailureTests
{
    [Fact]
    public async Task While_the_database_does_not_answer_the_api_says_503_saves_nothing_and_then_recovers()
    {
        var app = new AppFixture();
        await app.InitializeAsync();
        try
        {
            var alice = await app.SignIn("alice");
            var before = await alice.Get<List<BoardSummaryDto>>("api/boards");

            await app.Database.PauseAsync();
            var board = before[0].Id;
            var waited = Stopwatch.StartNew();
            await alice.PostAsJsonAsync($"api/boards/{board}/lists", new NameRequest("During the outage"))
                .Expect(HttpStatusCode.ServiceUnavailable);
            // The browser gives up after 20 seconds. The server must answer well before that,
            // or it could still apply a change that the user was told nothing about.
            Assert.InRange(waited.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(15));

            await app.Database.UnpauseAsync();
            await alice.NewBoard();
            var after = await alice.Get<List<BoardSummaryDto>>("api/boards");
            Assert.Contains(after, b => b.Id == board);
            Assert.DoesNotContain((await alice.Board(board)).Lists, l => l.Name == "During the outage");
        }
        finally
        {
            await app.DisposeAsync();
        }
    }
}

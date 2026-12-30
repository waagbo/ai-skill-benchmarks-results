using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

/// <summary>What happens when the database fails.</summary>
public sealed class FailureTests(AppFixture app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task While_the_database_is_away_requests_say_so_and_afterwards_work_again()
    {
        using var relay = new TcpRelay(app.ConnectionString);
        await using var server = new WebServer(relay.ConnectionString);
        using var browser = await server.SignedInAsync("alice@example.test");

        // The browser has its token before the database goes, as the client would.
        await browser.TokenAsync();
        relay.Cut();
        var read = await browser.SendAsync(HttpMethod.Get, "api/boards");
        var change = await browser.SendAsync(HttpMethod.Post, "api/boards", new CreateBoardRequest("While away"));
        using var page = server.CreateClient();
        var frame = await page.GetAsync("", Cancellation);
        relay.Repair();

        Assert.Equal((HttpStatusCode.ServiceUnavailable, ErrorCodes.Unavailable), await read.RefusalAsync());
        Assert.Equal((HttpStatusCode.ServiceUnavailable, ErrorCodes.Unavailable), await change.RefusalAsync());
        Assert.Equal(HttpStatusCode.OK, frame.StatusCode);
        var boards = await browser.GetAsync<List<BoardSummaryDto>>("api/boards");
        Assert.DoesNotContain(boards, b => b.Name == "While away");
    }

    [Fact]
    public async Task A_database_that_never_answers_counts_as_away()
    {
        using var relay = new TcpRelay(app.ConnectionString);
        await using var server = new WebServer(relay.ConnectionString);
        using var browser = await server.SignedInAsync("alice@example.test");

        relay.Silent = true;
        var response = await browser.SendAsync(HttpMethod.Get, "api/boards");
        relay.Silent = false;

        Assert.Equal((HttpStatusCode.ServiceUnavailable, ErrorCodes.Unavailable), await response.RefusalAsync());
        relay.Cut();
        relay.Repair();
        await browser.GetAsync<List<BoardSummaryDto>>("api/boards");
    }

    [Fact]
    public async Task A_change_that_fails_half_way_saves_nothing()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var card = await board.AddCardAsync("To do", "Before");
        var opened = await board.OpenAsync(card);
        await using var scope = app.Server.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;

        // The database refuses this one checklist item, in the middle of the save.
        await database.ExecuteSqlRawAsync(
            """
            CREATE OR REPLACE FUNCTION fail_item() RETURNS trigger LANGUAGE plpgsql AS
            $$ BEGIN RAISE EXCEPTION 'broken on purpose'; END $$;
            CREATE OR REPLACE TRIGGER fail_item BEFORE INSERT ON "ChecklistItems"
            FOR EACH ROW WHEN (NEW."Text" = 'fail here') EXECUTE FUNCTION fail_item();
            """,
            Cancellation);

        var response = await board.SaveAsync(card, opened.Unchanged() with
        {
            Title = "After",
            Checklist = [new(null, "Fine", false), new(null, "fail here", false)],
        });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("broken on purpose", await response.Content.ReadAsStringAsync(Cancellation));
        var after = await board.OpenAsync(card);
        Assert.Equal(("Before", 0, opened.Version), (after.Title, after.Checklist.Count, after.Version));
    }
}

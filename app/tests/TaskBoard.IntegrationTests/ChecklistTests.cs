using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class ChecklistTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    private static async Task<(HttpClient Client, BoardDto Board, CardDto Card)> OpenPricingAsync(AppFactory app)
    {
        var client = await app.SignInAsync("alice@example.test");
        var board = await client.SeededBoardAsync();
        return (client, board, board.Card("Design the pricing page"));
    }

    [Fact]
    public async Task Items_are_added_ticked_reworded_and_removed_together()
    {
        await using var app = NewApp();
        var (alice, board, card) = await OpenPricingAsync(app);
        var rows = card.Unchanged().Checklist.ToList();
        rows.RemoveAt(0);
        rows[2] = rows[2] with { Text = "  Draw the narrow version ", IsDone = true };
        rows.Add(new(null, "Ask for feedback", false));

        var response = await alice.SaveAsync(board, card, card.Unchanged() with { Checklist = [.. rows] });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = (await alice.BoardAsync(board.Id)).Card(card.Title);
        Assert.Equal(
            ["Agree on the plan names +", "Draw the desktop version +", "Draw the narrow version +", "Review with sales -", "Ask for feedback -"],
            after.Checklist.Select(i => $"{i.Text} {(i.IsDone ? '+' : '-')}"));
        Assert.Equal(rows[0].Id, after.Checklist[0].Id);
        Assert.Equal(2, after.Version);
    }

    [Fact]
    public async Task A_card_without_a_checklist_can_get_one_and_lose_it_again()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Write the redirect map");

        var saved = await (await alice.SaveAsync(board, card, card.Unchanged() with { Checklist = [new(null, "One", true)] }))
            .Content.ReadFromJsonAsync<CardDto>(Ct);
        await alice.SaveAsync(board, saved!, saved!.Unchanged() with { Checklist = [] });

        Assert.Empty((await alice.BoardAsync(board.Id)).Card(card.Title).Checklist);
    }

    public static TheoryData<string, ChecklistItemInput[]?> Invalid => new()
    {
        { "no checklist at all", null },
        { "blank item", [new(null, "  ", false)] },
        { "long item", [new(null, new string('a', TextLimits.ChecklistItem + 1), false)] },
        { "too many items", [.. Enumerable.Range(0, TextLimits.ChecklistItems + 1).Select(n => new ChecklistItemInput(null, "x", false))] },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public async Task An_invalid_checklist_is_refused_and_the_old_one_stays(string why, ChecklistItemInput[]? items)
    {
        await using var app = NewApp();
        var (alice, board, card) = await OpenPricingAsync(app);

        var response = await alice.SaveAsync(board, card, card.Unchanged() with { Checklist = items! });

        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, why);
        Assert.Equal(card.Checklist, (await alice.BoardAsync(board.Id)).Card(card.Title).Checklist);
    }
}

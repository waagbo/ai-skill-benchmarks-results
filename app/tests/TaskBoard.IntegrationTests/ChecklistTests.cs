using System.Net;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class ChecklistTests(PostgresServer postgres)
{
    private async Task<(BoardApp App, HttpClient Alice, CardDetail Card)> StartAsync()
    {
        var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();
        return (app, alice, await alice.CardAsync(board.Card("Design the pricing page").Id));
    }

    [Fact]
    public async Task Save_adds_ticks_renames_and_removes_items_in_one_go()
    {
        var (app, alice, card) = await StartAsync();
        await using var disposing = app;
        var items = card.Checklist.ToList();
        items[3] = items[3] with { Done = true };
        items[4] = items[4] with { Text = "  Review with marketing  " };
        items.RemoveAt(0);
        items.Add(new ChecklistItemDto(null, "Ship", false));

        (await alice.SaveAsync(card.Id, card.Unchanged() with { Checklist = [.. items] })).EnsureSuccessStatusCode();

        var saved = await alice.CardAsync(card.Id);
        Assert.Equal(
            ["x Agree on the plan names", "x Draw the desktop version", "x Draw the tablet version", "- Review with marketing", "- Ship"],
            saved.Checklist.Select(i => $"{(i.Done ? 'x' : '-')} {i.Text}"));
        Assert.Equal(card.Checklist[1].Id, saved.Checklist[0].Id);
        var onBoard = (await alice.RelaunchAsync()).Card("Design the pricing page");
        Assert.Equal((3, 5), (onBoard.ChecklistDone, onBoard.ChecklistTotal));
    }

    [Theory]
    [InlineData("empty text")]
    [InlineData("long text")]
    [InlineData("too many")]
    [InlineData("another card's item")]
    [InlineData("same item twice")]
    [InlineData("no list at all")]
    public async Task An_unusable_checklist_is_refused_and_nothing_changes(string problem)
    {
        var (app, alice, card) = await StartAsync();
        await using var disposing = app;
        var other = await alice.CardAsync((await alice.RelaunchAsync()).Card("Accessibility audit").Id);
        ChecklistItemDto[] items = problem switch
        {
            "empty text" => [new(null, "  ", false)],
            "long text" => [new(null, new string('x', 201), false)],
            "too many" => [.. Enumerable.Range(0, 101).Select(i => new ChecklistItemDto(null, $"{i}", false))],
            "another card's item" => [other.Checklist[0]],
            "same item twice" => [card.Checklist[0], card.Checklist[0]],
            _ => null!,
        };

        var response = await alice.SaveAsync(card.Id, card.Unchanged() with { Checklist = items });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var after = await alice.CardAsync(card.Id);
        Assert.Equal((1, 5), (after.Version, after.Checklist.Length));
    }
}

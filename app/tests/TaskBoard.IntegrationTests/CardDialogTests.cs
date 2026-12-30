using System.Net;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class CardDialogTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private async Task<(BoardApp App, HttpClient Alice, BoardDetail Board, CardDetail Card)> StartAsync(string title = "Design the pricing page")
    {
        var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();
        return (app, alice, board, await alice.CardAsync(board.Card(title).Id));
    }

    [Fact]
    public async Task Saving_changes_the_card()
    {
        var (app, alice, _, card) = await StartAsync();
        await using var disposing = app;

        var response = await alice.SaveAsync(card.Id, card.Unchanged() with
        {
            Title = "  Price it  ",
            Description = "One\r\nTwo",
            DueDate = new DateOnly(2027, 1, 2),
        });

        response.EnsureSuccessStatusCode();
        var saved = await alice.CardAsync(card.Id);
        Assert.Equal(("Price it", "One\nTwo", (DateOnly?)new DateOnly(2027, 1, 2), 2), (saved.Title, saved.Description, saved.DueDate, saved.Version));
        Assert.Equal(card.ListId, saved.ListId);
    }

    [Fact]
    public async Task Choosing_another_list_puts_the_card_at_its_bottom()
    {
        var (app, alice, board, card) = await StartAsync();
        await using var disposing = app;

        (await alice.SaveAsync(card.Id, card.Unchanged() with { ListId = board.List("Review").Id })).EnsureSuccessStatusCode();

        var after = await alice.RelaunchAsync();
        Assert.Equal(
            ["Accessibility audit", "Contact form with spam filter", "Design the pricing page"],
            after.List("Review").Cards.Select(c => c.Title));
    }

    [Fact]
    public async Task The_second_of_two_saves_is_refused_and_the_first_stays()
    {
        var (app, alice, _, card) = await StartAsync();
        await using var disposing = app;
        var bob = await app.SignedInAsync(Clients.Bob);
        var bobsCopy = await bob.CardAsync(card.Id);
        (await alice.SaveAsync(card.Id, card.Unchanged() with { Title = "Alice was first" })).EnsureSuccessStatusCode();

        var response = await bob.SaveAsync(card.Id, bobsCopy.Unchanged() with { Title = "Bob was late" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Alice was first", (await alice.CardAsync(card.Id)).Title);
    }

    [Fact]
    public async Task Of_saves_sent_at_the_same_moment_only_one_wins()
    {
        var (app, alice, _, card) = await StartAsync();
        await using var disposing = app;

        var responses = await Task.WhenAll(Enumerable.Range(0, 6)
            .Select(i => alice.SaveAsync(card.Id, card.Unchanged() with { Title = $"Save {i}" })));

        Assert.Single(responses, r => r.IsSuccessStatusCode);
        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("ok", "10001")]
    public async Task Unusable_text_is_refused_and_nothing_changes(string title, string description)
    {
        var (app, alice, _, card) = await StartAsync();
        await using var disposing = app;
        description = description == "10001" ? new string('x', 10_001) : description;

        var response = await alice.SaveAsync(card.Id, card.Unchanged() with { Title = title, Description = description });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(1, (await alice.CardAsync(card.Id)).Version);
    }

    [Fact]
    public async Task A_list_that_has_gone_is_refused_in_a_way_that_keeps_the_dialog_open()
    {
        var (app, alice, _, card) = await StartAsync();
        await using var disposing = app;

        var response = await alice.SaveAsync(card.Id, card.Unchanged() with { ListId = Guid.NewGuid() });

        // Not 404, which would mean the card itself is gone and close the dialog on the user's text.
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("no longer available", await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal(1, (await alice.CardAsync(card.Id)).Version);
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_can_neither_read_nor_save_a_card()
    {
        var (app, _, _, card) = await StartAsync();
        await using var disposing = app;
        var carol = await app.SignedInAsync(Clients.Carol);

        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"/api/cards/{card.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.SaveAsync(card.Id, card.Unchanged())).StatusCode);
    }
}

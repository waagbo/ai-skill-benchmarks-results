using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

internal static class CardRequests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>A save that changes nothing, to be altered with <c>with</c>.</summary>
    public static UpdateCardRequest Unchanged(this CardDto card) =>
        new(card.Version, card.Title, card.Description, card.DueDate, card.ListId,
            card.Checklist.Select(i => new ChecklistItemInput(i.Id, i.Text, i.IsDone)).ToArray(), card.LabelIds, card.AssigneeIds);

    public static Task<HttpResponseMessage> SaveAsync(this HttpClient client, BoardDto board, CardDto card, UpdateCardRequest request) =>
        client.PutAsJsonAsync($"/api/boards/{board.Id}/cards/{card.Id}", request, Ct);

    public static Task<HttpResponseMessage> OpenAsync(this HttpClient client, BoardDto board, CardDto card) =>
        client.GetAsync($"/api/boards/{board.Id}/cards/{card.Id}", Ct);

    public static Task ArchiveDirectlyAsync(this AppFactory app, Guid cardId) =>
        app.QueryAsync(db => db.Cards.Where(c => c.Id == cardId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.ArchivedAt, DateTimeOffset.UtcNow), Ct));
}

public class CardDialogTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    private static async Task<(HttpClient Client, BoardDto Board, CardDto Card)> OpenPricingAsync(AppFactory app, string email = "alice@example.test")
    {
        var client = await app.SignInAsync(email);
        var board = await client.SeededBoardAsync();
        return (client, board, board.Card("Design the pricing page"));
    }

    [Fact]
    public async Task Save_writes_title_description_and_due_date_together()
    {
        await using var app = NewApp();
        var (alice, board, card) = await OpenPricingAsync(app);

        var response = await alice.SaveAsync(board, card, card.Unchanged() with
        {
            Title = "  Design the plans page ",
            Description = "Line one\r\nLine two",
            DueDate = new DateOnly(2027, 2, 3),
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = await (await alice.OpenAsync(board, card)).Content.ReadFromJsonAsync<CardDto>(Ct);
        Assert.Equal("Design the plans page", after!.Title);
        Assert.Equal("Line one\nLine two", after.Description);
        Assert.Equal(new DateOnly(2027, 2, 3), after.DueDate);
        Assert.Equal(2, after.Version);
    }

    [Fact]
    public async Task The_due_date_can_be_cleared()
    {
        await using var app = NewApp();
        var (alice, board, card) = await OpenPricingAsync(app);

        await alice.SaveAsync(board, card, card.Unchanged() with { DueDate = null });

        Assert.Null((await alice.BoardAsync(board.Id)).Card(card.Title).DueDate);
    }

    [Fact]
    public async Task Choosing_another_list_moves_the_card_to_its_end()
    {
        await using var app = NewApp();
        var (alice, board, card) = await OpenPricingAsync(app);

        await alice.SaveAsync(board, card, card.Unchanged() with { ListId = board.List("Review").Id });

        var after = await alice.BoardAsync(board.Id);
        Assert.Equal(["Accessibility audit", "Contact form with spam filter", "Design the pricing page"], after.Titles("Review"));
        Assert.Equal(["Move the blog to the new CMS"], after.Titles("In progress"));
    }

    [Fact]
    public async Task Saving_without_changes_is_not_a_change()
    {
        await using var app = NewApp();
        var (alice, board, card) = await OpenPricingAsync(app);

        var response = await alice.SaveAsync(board, card, card.Unchanged());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, (await alice.BoardAsync(board.Id)).Card(card.Title).Version);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_save_never_overwrites_someone_elses_change(bool theyOnlyMovedIt)
    {
        await using var app = NewApp();
        var (alice, board, card) = await OpenPricingAsync(app);
        var bob = await app.SignInAsync("bob@example.test");
        if (theyOnlyMovedIt)
            await bob.PostAsJsonAsync($"/api/boards/{board.Id}/cards/{card.Id}/move", new MoveCardRequest(board.List("Done").Id, 0, 1), Ct);
        else
            await bob.SaveAsync(board, card, card.Unchanged() with { Description = "Bob's text" });
        var bobs = await (await bob.OpenAsync(board, card)).Content.ReadFromJsonAsync<CardDto>(Ct);

        var response = await alice.SaveAsync(board, card, card.Unchanged() with { Title = "Alice's title" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(CardMessages.ChangedByOther, await response.Content.ReadAsStringAsync(Ct));
        var after = await (await alice.OpenAsync(board, card)).Content.ReadFromJsonAsync<CardDto>(Ct);
        Assert.Equal((bobs!.Title, bobs.Description, bobs.ListId, bobs.Version), (after!.Title, after.Description, after.ListId, after.Version));
    }

    [Fact]
    public async Task Another_card_moving_around_it_does_not_count_as_a_change()
    {
        await using var app = NewApp();
        var (alice, board, card) = await OpenPricingAsync(app);
        var neighbour = board.Card("Move the blog to the new CMS");
        await alice.PostAsJsonAsync($"/api/boards/{board.Id}/cards/{neighbour.Id}/move", new MoveCardRequest(card.ListId, 0, 1), Ct);

        var response = await alice.SaveAsync(board, card, card.Unchanged() with { Title = "Still mine" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["Move the blog to the new CMS", "Still mine"], (await alice.BoardAsync(board.Id)).Titles("In progress"));
    }

    [Fact]
    public async Task An_archived_card_cannot_be_opened_or_saved()
    {
        await using var app = NewApp();
        var (alice, board, card) = await OpenPricingAsync(app);
        await app.ArchiveDirectlyAsync(card.Id);

        var open = await alice.OpenAsync(board, card);
        var save = await alice.SaveAsync(board, card, card.Unchanged() with { Title = "Too late" });

        Assert.Equal(HttpStatusCode.NotFound, open.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, save.StatusCode);
        Assert.Contains(CardMessages.Archived, await save.Content.ReadAsStringAsync(Ct));
        Assert.Equal(card.Title, await app.QueryAsync(db => db.Cards.Where(c => c.Id == card.Id).Select(c => c.Title).SingleAsync(Ct)));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("   ", 0)]
    [InlineData("Fine", TextLimits.Description + 1)]
    public async Task Invalid_text_is_refused_and_nothing_is_written(string title, int descriptionLength)
    {
        await using var app = NewApp();
        var (alice, board, card) = await OpenPricingAsync(app);

        var response = await alice.SaveAsync(board, card,
            card.Unchanged() with { Title = title, Description = new string('a', descriptionLength) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(1, (await alice.BoardAsync(board.Id)).Card(card.Title).Version);
    }

    [Fact]
    public async Task Outsiders_can_neither_open_nor_save_a_card()
    {
        await using var app = NewApp();
        var (_, board, card) = await OpenPricingAsync(app);
        var carol = await app.SignInAsync("carol@example.test");

        Assert.Equal(HttpStatusCode.NotFound, (await carol.OpenAsync(board, card)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.SaveAsync(board, card, card.Unchanged() with { Title = "Mine" })).StatusCode);
    }

    [Fact]
    public async Task A_card_cannot_be_sent_to_a_list_that_is_not_on_its_board()
    {
        await using var app = NewApp();
        var (alice, board, card) = await OpenPricingAsync(app);

        var response = await alice.SaveAsync(board, card, card.Unchanged() with { ListId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

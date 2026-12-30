using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class ArchiveTests(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly TestApp _app = new(postgres);
    private HttpClient _bob = null!;
    private BoardDto _board = null!;
    private CardDto _card = null!;

    public async ValueTask InitializeAsync()
    {
        _bob = await _app.SignInAsync(TestApp.Bob);
        _board = await _bob.SeededBoardAsync();
        _card = _board.Card("Design the pricing page");
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task<HttpResponseMessage> ArchiveAsync(CardDto card, HttpClient? client = null) =>
        (client ?? _bob).PostAsJsonAsync($"/api/cards/{card.Id}/archive", new ArchiveCardRequest(card.Version), Ct);

    private Task<HttpResponseMessage> RestoreAsync(ArchivedCardDto card, Guid listId, HttpClient? client = null) =>
        (client ?? _bob).PostAsJsonAsync($"/api/cards/{card.Id}/restore", new RestoreCardRequest(listId, card.Version), Ct);

    private async Task<ArchivedCardDto[]> ArchivedAsync() =>
        (await _bob.GetFromJsonAsync<ArchivedCardDto[]>($"/api/boards/{_board.Id}/archived", Ct))!;

    [Fact]
    public async Task An_archived_card_leaves_the_board_and_is_listed_newest_first()
    {
        (await ArchiveAsync(_card)).EnsureSuccessStatusCode();
        (await ArchiveAsync(_board.Card("Write the redirect map"))).EnsureSuccessStatusCode();

        var board = await _bob.BoardAsync(_board.Id);
        Assert.DoesNotContain(board.Lists.SelectMany(l => l.Cards), c => c.Id == _card.Id);
        var archived = await ArchivedAsync();
        Assert.Equal(["Write the redirect map", "Design the pricing page"], archived.Select(c => c.Title));
        Assert.Equal(("In progress", false), (archived[1].ListName, archived[1].ListRemoved));
        Assert.Equal(_card.DueDate, archived[1].DueDate);
        Assert.Equal(_card.LabelIds, archived[1].LabelIds);
    }

    [Fact]
    public async Task A_restored_card_goes_to_the_bottom_of_its_list_with_all_its_fields()
    {
        (await ArchiveAsync(_card)).EnsureSuccessStatusCode();

        (await RestoreAsync((await ArchivedAsync())[0], _card.ListId)).EnsureSuccessStatusCode();

        var restored = (await _bob.BoardAsync(_board.Id)).List("In progress").Cards[^1];
        Assert.Equal((_card.Id, _card.Title, _card.Description, _card.DueDate), (restored.Id, restored.Title, restored.Description, restored.DueDate));
        Assert.Equal(_card.LabelIds, restored.LabelIds);
        Assert.Equal(_card.AssigneeIds, restored.AssigneeIds);
        Assert.Equal(_card.Checklist, restored.Checklist);
        Assert.Empty(await ArchivedAsync());
    }

    [Fact]
    public async Task When_the_list_has_been_removed_another_one_takes_the_card()
    {
        var done = _board.Card("Set up the staging environment");
        (await ArchiveAsync(done)).EnsureSuccessStatusCode();
        (await _bob.DeleteAsync($"/api/lists/{done.ListId}", Ct)).EnsureSuccessStatusCode();
        var archived = (await ArchivedAsync())[0];
        Assert.True(archived.ListRemoved);

        var toRemoved = await RestoreAsync(archived, done.ListId);
        var toReview = await RestoreAsync(archived, _board.List("Review").Id);

        Assert.Equal(HttpStatusCode.Conflict, toRemoved.StatusCode);
        toReview.EnsureSuccessStatusCode();
        Assert.Equal(done.Title, (await _bob.BoardAsync(_board.Id)).List("Review").Cards[^1].Title);
    }

    [Fact]
    public async Task An_archived_card_cannot_be_read_saved_or_moved()
    {
        (await ArchiveAsync(_card)).EnsureSuccessStatusCode();

        var read = await _bob.GetAsync($"/api/cards/{_card.Id}", Ct);
        var save = await _bob.PutAsJsonAsync(
            $"/api/cards/{_card.Id}",
            new SaveCardRequest(_card.Version + 1, "x", "", _card.ListId, null, [], [], []), Ct);
        var move = await _bob.PostAsJsonAsync(
            $"/api/cards/{_card.Id}/move", new MoveCardRequest(_card.ListId, 0, _card.Version + 1), Ct);

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, save.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, move.StatusCode);
    }

    [Fact]
    public async Task Archiving_and_restoring_need_the_current_version()
    {
        var alice = await _app.SignInAsync(TestApp.Alice);
        (await ArchiveAsync(_card, alice)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await ArchiveAsync(_card)).StatusCode);

        var seen = (await ArchivedAsync())[0];
        (await RestoreAsync(seen, _card.ListId, alice)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, (await RestoreAsync(seen, _card.ListId)).StatusCode);
    }

    [Fact]
    public async Task A_non_member_cannot_archive_list_or_restore()
    {
        var carol = await _app.SignInAsync(TestApp.Carol);
        (await ArchiveAsync(_card)).EnsureSuccessStatusCode();
        var archived = (await ArchivedAsync())[0];

        var archive = await ArchiveAsync(_board.Card("Write the redirect map"), carol);
        var list = await carol.GetAsync($"/api/boards/{_board.Id}/archived", Ct);
        var restore = await RestoreAsync(archived, _card.ListId, carol);

        Assert.All([archive, list, restore], r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }
}

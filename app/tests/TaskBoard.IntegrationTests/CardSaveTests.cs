using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class CardSaveTests(PostgresFixture postgres) : IAsyncLifetime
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

    private SaveCardRequest Unchanged() =>
        new(
            _card.Version, _card.Title, _card.Description, _card.ListId, _card.DueDate,
            [.. _card.Checklist.Select(i => new ChecklistItemDraft(i.Id, i.Text, i.Done))],
            [.. _card.LabelIds], [.. _card.AssigneeIds]);

    private Task<HttpResponseMessage> SaveAsync(SaveCardRequest request, HttpClient? client = null) =>
        (client ?? _bob).PutAsJsonAsync($"/api/cards/{_card.Id}", request, Ct);

    private async Task<CardDto> ReadAsync() => (await _bob.GetFromJsonAsync<CardDto>($"/api/cards/{_card.Id}", Ct))!;

    [Fact]
    public async Task A_saved_card_is_read_back_with_the_changes()
    {
        var due = new DateOnly(2027, 3, 1);

        var response = await SaveAsync(Unchanged() with { Title = " Prices ", Description = "New\r\ntext", DueDate = due });

        response.EnsureSuccessStatusCode();
        var card = await ReadAsync();
        Assert.Equal(("Prices", "New\ntext", due, _card.Version + 1), (card.Title, card.Description, card.DueDate, card.Version));
    }

    [Fact]
    public async Task The_due_date_can_be_cleared()
    {
        (await SaveAsync(Unchanged() with { DueDate = null })).EnsureSuccessStatusCode();

        Assert.Null((await ReadAsync()).DueDate);
    }

    [Fact]
    public async Task Choosing_another_list_moves_the_card_to_its_bottom()
    {
        (await SaveAsync(Unchanged() with { ListId = _board.List("Review").Id })).EnsureSuccessStatusCode();

        var review = (await _bob.BoardAsync(_board.Id)).List("Review");
        Assert.Equal(_card.Title, review.Cards[^1].Title);
    }

    [Fact]
    public async Task Saving_without_changing_the_list_keeps_the_position()
    {
        (await SaveAsync(Unchanged())).EnsureSuccessStatusCode();

        Assert.Equal(_card.Title, (await _bob.BoardAsync(_board.Id)).List("In progress").Cards[0].Title);
    }

    [Fact]
    public async Task An_invalid_card_is_rejected_and_left_as_it_was()
    {
        var response = await SaveAsync(Unchanged() with { Title = " ", Description = "changed" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(_card.Description, (await ReadAsync()).Description);
    }

    private async Task<List<(Guid Id, DateTimeOffset? RemovedAt)>> StoredItemsAsync()
    {
        await using var scope = _app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var card = await db.Cards.Include(c => c.Checklist).SingleAsync(c => c.Id == _card.Id, Ct);
        return [.. card.Checklist.Select(i => (i.Id, i.RemovedAt))];
    }

    [Fact]
    public async Task Checklist_items_can_be_added_ticked_renamed_and_removed()
    {
        var items = Unchanged().Checklist;
        var removed = items[0].Id!.Value;
        items.RemoveAt(0);
        items[2] = items[2] with { Done = true };
        items[3] = items[3] with { Text = " Review with marketing " };
        items.Add(new ChecklistItemDraft(null, "Publish", false));

        (await SaveAsync(Unchanged() with { Checklist = items })).EnsureSuccessStatusCode();

        Assert.Equal(
            [
                ("Agree on the plan names", true), ("Draw the desktop version", true),
                ("Draw the tablet version", true), ("Review with marketing", false), ("Publish", false),
            ],
            (await ReadAsync()).Checklist.Select(i => (i.Text, i.Done)));
        // Removed items are hidden, not deleted.
        Assert.NotNull((await StoredItemsAsync()).Single(i => i.Id == removed).RemovedAt);
    }

    [Fact]
    public async Task An_item_of_another_card_cannot_be_taken_over()
    {
        var foreign = _board.Card("Accessibility audit").Checklist[0];

        var response = await SaveAsync(Unchanged() with { Checklist = [new(foreign.Id, "Mine now", false)] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(5, (await ReadAsync()).Checklist.Count);
    }

    private Guid LabelId(string name) => _board.Labels.Single(l => l.Name == name).Id;

    private Guid MemberId(string name) => _board.Members.Single(m => m.Name == name).Id;

    [Fact]
    public async Task Labels_and_assignees_are_saved_with_the_labels_in_the_chosen_order()
    {
        List<Guid> labels = [LabelId("Research"), LabelId("Design")];

        (await SaveAsync(Unchanged() with { LabelIds = labels, AssigneeIds = [MemberId("Bob Lind")] })).EnsureSuccessStatusCode();

        var card = await ReadAsync();
        Assert.Equal(labels, card.LabelIds);
        Assert.Equal([MemberId("Bob Lind")], card.AssigneeIds);
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_cannot_be_assigned()
    {
        var carol = await _app.SignInAsync(TestApp.Carol);
        var carolId = (await carol.GetFromJsonAsync<UserDto>("/api/auth/me", Ct))!.Id;

        var response = await SaveAsync(Unchanged() with { AssigneeIds = [carolId] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_label_of_another_board_cannot_be_put_on_a_card()
    {
        var created = await _bob.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Other"), Ct);
        var other = (await created.Content.ReadFromJsonAsync<BoardSummaryDto>(Ct))!;
        var foreign = (await _bob.BoardAsync(other.Id)).Labels[0];

        var response = await SaveAsync(Unchanged() with { LabelIds = [foreign.Id] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_second_of_two_saves_is_refused_and_the_first_remains()
    {
        var alice = await _app.SignInAsync(TestApp.Alice);
        (await SaveAsync(Unchanged() with { Title = "Alice was here" }, alice)).EnsureSuccessStatusCode();

        var response = await SaveAsync(Unchanged() with { Title = "Bob was here" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Alice was here", (await ReadAsync()).Title);
    }

    [Fact]
    public async Task A_non_member_cannot_read_or_save_a_card()
    {
        var carol = await _app.SignInAsync(TestApp.Carol);

        var read = await carol.GetAsync($"/api/cards/{_card.Id}", Ct);
        var save = await SaveAsync(Unchanged(), carol);

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, save.StatusCode);
    }
}

using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class CardSaveTests(AppFixture app)
{
    private async Task<(TestBoard Board, Guid Card)> OneCardAsync()
    {
        var board = await TestBoard.CreateAsync(app.Server, "To do", "Done");
        return (board, await board.AddCardAsync("To do", "Write"));
    }

    [Fact]
    public async Task A_saved_card_keeps_its_title_description_due_date_and_checklist()
    {
        var (board, id) = await OneCardAsync();
        using var _ = board;
        var opened = await board.OpenAsync(id);

        var response = await board.SaveAsync(id, opened.Unchanged() with
        {
            Title = " Write the text ",
            Description = "Two pages.\nNo more.",
            Due = new DateOnly(2027, 1, 31),
            Checklist = [new(null, " Draft ", true), new(null, "Proofread", false)],
        });

        response.EnsureSuccessStatusCode();
        var card = await board.OpenAsync(id);
        Assert.Equal(("Write the text", "Two pages.\nNo more.", new DateOnly(2027, 1, 31)),
            (card.Title, card.Description, card.Due));
        Assert.Equal([("Draft", true), ("Proofread", false)], card.Checklist.Select(i => (i.Text, i.Done)));
        var onBoard = await board.CardAsync("Write the text");
        Assert.Equal((1, 2), (onBoard.ChecklistDone, onBoard.ChecklistTotal));
    }

    [Fact]
    public async Task Checklist_items_are_ticked_renamed_and_removed()
    {
        var (board, id) = await OneCardAsync();
        using var _ = board;
        await board.SaveAsync(id, (await board.OpenAsync(id)).Unchanged() with
        {
            Checklist = [new(null, "One", false), new(null, "Two", false), new(null, "Three", false)],
        });
        var opened = await board.OpenAsync(id);

        var response = await board.SaveAsync(id, opened.Unchanged() with
        {
            Checklist = [opened.Checklist[0] with { Done = true }, opened.Checklist[2] with { Text = "3" }],
        });

        response.EnsureSuccessStatusCode();
        var card = await board.OpenAsync(id);
        Assert.Equal([("One", true), ("3", false)], card.Checklist.Select(i => (i.Text, i.Done)));
        Assert.Equal(
            [opened.Checklist[0].Id, opened.Checklist[2].Id], card.Checklist.Select(i => i.Id));
    }

    [Fact]
    public async Task Choosing_another_list_puts_the_card_at_its_bottom()
    {
        var (board, id) = await OneCardAsync();
        using var _ = board;
        await board.AddCardAsync("Done", "Old");

        var response = await board.SaveAsync(
            id, (await board.OpenAsync(id)).Unchanged() with { ListId = (await board.ListAsync("Done")).Id });

        response.EnsureSuccessStatusCode();
        Assert.Equal(["Old", "Write"], await board.TitlesAsync("Done"));
        Assert.Empty(await board.TitlesAsync("To do"));
    }

    [Theory]
    [InlineData("", "", "item")]
    [InlineData("Title", "", " ")]
    [InlineData("201", "", "item")]
    [InlineData("Title", "10001", "item")]
    [InlineData("Title", "", "201")]
    public async Task A_save_that_breaks_the_limits_changes_nothing(string title, string description, string item)
    {
        // A number stands for text of that length.
        static string Text(string value) => int.TryParse(value, out var length) ? new string('a', length) : value;
        var (board, id) = await OneCardAsync();
        using var _ = board;
        var opened = await board.OpenAsync(id);

        var response = await board.SaveAsync(id, opened.Unchanged() with
        {
            Title = Text(title),
            Description = Text(description),
            Checklist = [new(null, Text(item), false)],
        });

        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await response.RefusalAsync());
        var card = await board.OpenAsync(id);
        Assert.Equal(("Write", "", 0), (card.Title, card.Description, card.Checklist.Count));
    }

    [Fact]
    public async Task A_save_with_a_missing_checklist_item_is_refused()
    {
        var (board, id) = await OneCardAsync();
        using var _ = board;
        var opened = await board.OpenAsync(id);

        var response = await board.SaveAsync(id, opened.Unchanged() with { Checklist = [null!] });

        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await response.RefusalAsync());
    }

    [Fact]
    public async Task A_save_over_someone_elses_change_is_refused()
    {
        var (board, id) = await OneCardAsync();
        using var _ = board;
        var mine = await board.OpenAsync(id);
        (await board.SaveAsync(id, mine.Unchanged() with { Title = "Theirs" })).EnsureSuccessStatusCode();

        var response = await board.SaveAsync(id, mine.Unchanged() with { Title = "Mine" });

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.CardChanged), await response.RefusalAsync());
        Assert.Equal("Theirs", (await board.OpenAsync(id)).Title);
    }

    [Fact]
    public async Task A_save_after_someone_else_dragged_the_card_is_refused()
    {
        var (board, id) = await OneCardAsync();
        using var _ = board;
        var mine = await board.OpenAsync(id);
        (await board.DragAsync("Write", "Done")).EnsureSuccessStatusCode();

        var response = await board.SaveAsync(id, mine.Unchanged() with { Title = "Mine" });

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.CardChanged), await response.RefusalAsync());
        Assert.Equal(["Write"], await board.TitlesAsync("Done"));
    }

    [Fact]
    public async Task A_save_after_someone_else_removed_the_card_is_refused()
    {
        var (board, id) = await OneCardAsync();
        using var _ = board;
        var mine = await board.OpenAsync(id);
        (await board.ArchiveAsync(id)).EnsureSuccessStatusCode();

        var response = await board.SaveAsync(id, mine.Unchanged() with { Title = "Mine" });

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.CardArchived), await response.RefusalAsync());
        Assert.Equal("Write", (await board.OpenAsync(id)).Title);
    }

    [Fact]
    public async Task A_save_into_a_list_that_was_just_removed_is_refused()
    {
        var (board, id) = await OneCardAsync();
        using var _ = board;
        var opened = await board.OpenAsync(id);
        var done = (await board.ListAsync("Done")).Id;
        (await board.Owner.SendAsync(HttpMethod.Delete, $"{board.Url}/lists/{done}")).EnsureSuccessStatusCode();

        var response = await board.SaveAsync(id, opened.Unchanged() with { ListId = done });

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.ListRemoved), await response.RefusalAsync());
        Assert.Equal(["Write"], await board.TitlesAsync("To do"));
    }

    [Fact]
    public async Task A_card_of_another_board_cannot_be_opened_or_changed_through_this_one()
    {
        var (board, _) = await OneCardAsync();
        var (other, foreign) = await OneCardAsync();
        using var first = board;
        using var second = other;
        var theirs = await other.OpenAsync(foreign);

        var opened = await board.Owner.SendAsync(HttpMethod.Get, $"{board.Url}/cards/{foreign}");
        var saved = await board.SaveAsync(foreign, theirs.Unchanged() with { Title = "Mine" });
        var archived = await board.ArchiveAsync(foreign);

        Assert.Equal(HttpStatusCode.NotFound, opened.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, saved.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, archived.StatusCode);
        Assert.Equal("Write", (await other.OpenAsync(foreign)).Title);
    }
}

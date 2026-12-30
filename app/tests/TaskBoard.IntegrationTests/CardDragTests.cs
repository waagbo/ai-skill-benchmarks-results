using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class CardDragTests(AppFixture app)
{
    private async Task<TestBoard> BoardAsync()
    {
        var board = await TestBoard.CreateAsync(app.Server, "To do", "Done");
        foreach (var title in new[] { "A", "B", "C" })
        {
            await board.AddCardAsync("To do", title);
        }

        return board;
    }

    [Fact]
    public async Task A_card_is_dragged_within_its_list()
    {
        using var board = await BoardAsync();

        (await board.DragAsync("A", "To do", over: "C")).EnsureSuccessStatusCode();
        Assert.Equal(["B", "C", "A"], await board.TitlesAsync("To do"));
        (await board.DragAsync("A", "To do", over: "B")).EnsureSuccessStatusCode();
        Assert.Equal(["A", "B", "C"], await board.TitlesAsync("To do"));
    }

    [Fact]
    public async Task A_card_is_dragged_into_an_empty_list_and_onto_a_card_of_another_list()
    {
        using var board = await BoardAsync();

        (await board.DragAsync("B", "Done")).EnsureSuccessStatusCode();
        (await board.DragAsync("C", "Done", over: "B")).EnsureSuccessStatusCode();
        (await board.DragAsync("A", "Done")).EnsureSuccessStatusCode();

        Assert.Equal(["C", "B", "A"], await board.TitlesAsync("Done"));
        Assert.Empty(await board.TitlesAsync("To do"));
    }

    [Theory]
    [InlineData("C", null)]
    [InlineData("A", "A")]
    public async Task A_drop_that_leaves_a_card_where_it_is_is_not_a_move(string title, string? over)
    {
        using var board = await BoardAsync();
        var card = await board.CardAsync(title);
        var opened = await board.OpenAsync(card.Id);

        var response = await board.DragAsync(title, "To do", over);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["A", "B", "C"], await board.TitlesAsync("To do"));
        Assert.Equal(card.Placement, (await board.CardAsync(title)).Placement);
        var save = await board.SaveAsync(card.Id, opened.Unchanged() with { Description = "Still mine to save" });
        Assert.Equal(HttpStatusCode.NoContent, save.StatusCode);
    }

    [Fact]
    public async Task A_card_that_someone_else_moved_is_not_dragged_again()
    {
        using var board = await BoardAsync();
        var seen = (await board.CardAsync("A")).Placement;
        (await board.DragAsync("A", "Done")).EnsureSuccessStatusCode();

        var response = await board.DragAsync("A", "To do", placement: seen);

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.CardMoved), await response.RefusalAsync());
        Assert.Equal(["A"], await board.TitlesAsync("Done"));
    }

    [Fact]
    public async Task A_card_that_someone_else_removed_is_not_dragged()
    {
        using var board = await BoardAsync();
        var card = await board.CardAsync("A");
        (await board.ArchiveAsync(card.Id)).EnsureSuccessStatusCode();

        var response = await board.Owner.SendAsync(
            HttpMethod.Post,
            $"{board.Url}/cards/{card.Id}/move",
            new MoveCardRequest((await board.ListAsync("Done")).Id, null, card.Placement));

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.CardMoved), await response.RefusalAsync());
        Assert.Empty(await board.TitlesAsync("Done"));
    }

    [Fact]
    public async Task A_card_that_someone_else_only_edited_can_still_be_dragged()
    {
        using var board = await BoardAsync();
        var card = await board.CardAsync("A");
        var opened = await board.OpenAsync(card.Id);
        (await board.SaveAsync(card.Id, opened.Unchanged() with { Description = "Edited" })).EnsureSuccessStatusCode();

        var response = await board.DragAsync("A", "Done", placement: card.Placement);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task A_drop_on_a_card_that_has_left_the_list_is_refused()
    {
        using var board = await BoardAsync();
        var over = await board.CardAsync("C");
        var dragged = await board.CardAsync("A");
        (await board.DragAsync("C", "Done")).EnsureSuccessStatusCode();

        var response = await board.Owner.SendAsync(
            HttpMethod.Post,
            $"{board.Url}/cards/{dragged.Id}/move",
            new MoveCardRequest((await board.ListAsync("To do")).Id, over.Id, dragged.Placement));

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.CardMoved), await response.RefusalAsync());
        Assert.Equal(["A", "B"], await board.TitlesAsync("To do"));
    }
}

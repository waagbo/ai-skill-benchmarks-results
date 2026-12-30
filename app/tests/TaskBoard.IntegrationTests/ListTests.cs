using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class ListTests(AppFixture app)
{
    private Task<TestBoard> ThreeListsAsync() => TestBoard.CreateAsync(app.Server, "A", "B", "C");

    private static async Task<IEnumerable<string>> NamesAsync(TestBoard board) =>
        (await board.ReadAsync()).Lists.Select(l => l.Name);

    private static async Task<HttpResponseMessage> MoveAsync(TestBoard board, Guid list, bool right) =>
        await board.Owner.SendAsync(HttpMethod.Post, $"{board.Url}/lists/{list}/move", new MoveListRequest(right));

    [Fact]
    public async Task A_new_list_goes_to_the_end()
    {
        using var board = await ThreeListsAsync();

        await board.AddListAsync("  D ");

        Assert.Equal(["A", "B", "C", "D"], await NamesAsync(board));
    }

    [Fact]
    public async Task A_list_is_renamed()
    {
        using var board = await ThreeListsAsync();
        var list = (await board.ListAsync("B")).Id;

        var response = await board.Owner.SendAsync(
            HttpMethod.Put, $"{board.Url}/lists/{list}/name", new ListNameRequest(" Doing "));

        response.EnsureSuccessStatusCode();
        Assert.Equal(["A", "Doing", "C"], await NamesAsync(board));
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("12345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901")]
    public async Task A_list_name_that_breaks_the_limits_is_refused(string name)
    {
        using var board = await ThreeListsAsync();
        var list = (await board.ListAsync("B")).Id;

        var added = await board.Owner.SendAsync(HttpMethod.Post, $"{board.Url}/lists", new ListNameRequest(name));
        var renamed = await board.Owner.SendAsync(
            HttpMethod.Put, $"{board.Url}/lists/{list}/name", new ListNameRequest(name));

        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await added.RefusalAsync());
        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await renamed.RefusalAsync());
        Assert.Equal(["A", "B", "C"], await NamesAsync(board));
    }

    [Fact]
    public async Task A_list_moves_one_place_and_stays_at_the_end_of_the_row()
    {
        using var board = await ThreeListsAsync();
        var a = (await board.ListAsync("A")).Id;

        (await MoveAsync(board, a, right: true)).EnsureSuccessStatusCode();
        Assert.Equal(["B", "A", "C"], await NamesAsync(board));
        (await MoveAsync(board, a, right: false)).EnsureSuccessStatusCode();
        (await MoveAsync(board, a, right: false)).EnsureSuccessStatusCode();
        Assert.Equal(["A", "B", "C"], await NamesAsync(board));
    }

    [Fact]
    public async Task An_empty_list_can_be_removed_and_moving_skips_it()
    {
        using var board = await ThreeListsAsync();
        var (a, b) = ((await board.ListAsync("A")).Id, (await board.ListAsync("B")).Id);

        (await board.Owner.SendAsync(HttpMethod.Delete, $"{board.Url}/lists/{b}")).EnsureSuccessStatusCode();
        (await MoveAsync(board, a, right: true)).EnsureSuccessStatusCode();

        Assert.Equal(["C", "A"], await NamesAsync(board));
    }

    [Fact]
    public async Task A_list_with_cards_is_not_removed()
    {
        using var board = await ThreeListsAsync();
        await board.AddCardAsync("B", "Keep me");
        var list = (await board.ListAsync("B")).Id;

        var response = await board.Owner.SendAsync(HttpMethod.Delete, $"{board.Url}/lists/{list}");

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.ListHasCards), await response.RefusalAsync());
        Assert.Equal(["A", "B", "C"], await NamesAsync(board));
    }

    [Fact]
    public async Task A_removed_list_takes_no_card_and_no_new_name()
    {
        using var board = await ThreeListsAsync();
        var list = (await board.ListAsync("B")).Id;
        (await board.Owner.SendAsync(HttpMethod.Delete, $"{board.Url}/lists/{list}")).EnsureSuccessStatusCode();

        var card = await board.Owner.SendAsync(
            HttpMethod.Post, $"{board.Url}/lists/{list}/cards", new CreateCardRequest("Late"));
        var name = await board.Owner.SendAsync(
            HttpMethod.Put, $"{board.Url}/lists/{list}/name", new ListNameRequest("Late"));

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.ListRemoved), await card.RefusalAsync());
        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.ListRemoved), await name.RefusalAsync());
    }

    [Fact]
    public async Task A_list_of_another_board_is_not_found_on_this_one()
    {
        using var board = await ThreeListsAsync();
        using var other = await ThreeListsAsync();
        var foreign = (await other.ListAsync("A")).Id;

        var renamed = await board.Owner.SendAsync(
            HttpMethod.Put, $"{board.Url}/lists/{foreign}/name", new ListNameRequest("Mine"));
        var removed = await board.Owner.SendAsync(HttpMethod.Delete, $"{board.Url}/lists/{foreign}");
        var added = await board.Owner.SendAsync(
            HttpMethod.Post, $"{board.Url}/lists/{foreign}/cards", new CreateCardRequest("Mine"));

        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.NotFound), await renamed.RefusalAsync());
        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.NotFound), await removed.RefusalAsync());
        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.NotFound), await added.RefusalAsync());
        Assert.Equal(["A", "B", "C"], await NamesAsync(other));
    }
}

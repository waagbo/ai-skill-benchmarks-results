using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class SaveCardTests(AppFixture app)
{
    [Fact]
    public async Task Saving_stores_the_fields()
    {
        var (client, board) = await ArrangeAsync("Fields", "a");
        var card = board.Lists[0].Cards[0];
        var due = new DateOnly(2027, 3, 1);

        (await client.SaveAsync(board.Id, card, card.Edit(board.Lists[0].Id) with { Title = " New ", Description = "Line 1\nLine 2", DueDate = due }))
            .EnsureSuccessStatusCode();

        var saved = (await client.BoardAsync(board.Id)).Lists[0].Cards[0];
        Assert.Equal(("New", "Line 1\nLine 2", due), (saved.Title, saved.Description, saved.DueDate!.Value));
    }

    [Theory]
    [InlineData("c", "Todo", 1, "c a b", "")] // up within the list
    [InlineData("a", "Todo", 2, "b a c", "")] // down within the list
    [InlineData("b", "Done", 1, "a c", "b")] // to a position in another list
    [InlineData("a", "Done", null, "b c", "a")] // another list without a position: the bottom
    public async Task The_dialog_moves_by_list_and_position(string title, string to, int? position, string todo, string done)
    {
        var (client, board) = await ArrangeAsync($"Move {title} {to} {position}", "a", "b", "c");
        var card = board.Lists[0].Cards.Single(c => c.Title == title);
        var list = board.Lists.Single(l => l.Name == to);

        (await client.SaveAsync(board.Id, card, card.Edit(list.Id) with { Position = position })).EnsureSuccessStatusCode();

        var after = await client.BoardAsync(board.Id);
        Assert.Equal(todo, string.Join(' ', after.Lists[0].Cards.Select(c => c.Title)));
        Assert.Equal(done, string.Join(' ', after.Lists[1].Cards.Select(c => c.Title)));
    }

    [Fact]
    public async Task The_second_of_two_changes_is_refused_and_the_first_stays()
    {
        var (first, board) = await ArrangeAsync("Two editors", "a");
        var second = await app.SignInAsync(AppFixture.Alice);
        var card = board.Lists[0].Cards[0];
        var list = board.Lists[0].Id;
        (await first.SaveAsync(board.Id, card, card.Edit(list) with { Title = "first" })).EnsureSuccessStatusCode();

        var response = await second.SaveAsync(board.Id, card, card.Edit(list) with { Title = "second" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Someone else changed this card.", (await response.Content.ReadFromJsonAsync<ApiError>())!.Message);
        Assert.Equal("first", (await second.BoardAsync(board.Id)).Lists[0].Cards[0].Title);
    }

    [Fact]
    public async Task Saving_without_changes_does_not_make_others_stale()
    {
        var (client, board) = await ArrangeAsync("Untouched", "a");
        var card = board.Lists[0].Cards[0];

        (await client.SaveAsync(board.Id, card, card.Edit(board.Lists[0].Id))).EnsureSuccessStatusCode();

        Assert.Equal(card.Version, (await client.BoardAsync(board.Id)).Lists[0].Cards[0].Version);
    }

    [Fact]
    public async Task Invalid_input_is_refused()
    {
        var (client, board) = await ArrangeAsync("Invalid", "a");
        var card = board.Lists[0].Cards[0];
        var edit = card.Edit(board.Lists[0].Id);

        foreach (var request in new[] { edit with { Title = " " }, edit with { Description = new string('a', 10_001) } })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SaveAsync(board.Id, card, request)).StatusCode);
    }

    private async Task<(HttpClient, BoardDto)> ArrangeAsync(string name, params string[] cards)
    {
        var client = await app.SignInAsync(AppFixture.Alice);
        var board = await client.CreateBoardAsync(name);
        var todo = await client.AddListAsync(board.Id, "Todo");
        await client.AddListAsync(board.Id, "Done");
        foreach (var card in cards)
            await client.AddCardAsync(board.Id, todo, card);
        return (client, await client.BoardAsync(board.Id));
    }
}

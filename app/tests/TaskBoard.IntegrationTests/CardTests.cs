using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class CardTests(AppFixture app)
{
    [Fact]
    public async Task A_new_card_needs_only_a_title_and_goes_to_the_bottom_of_its_list()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        await board.AddCardAsync("To do", "First");

        await board.AddCardAsync("To do", "  Second  ");

        Assert.Equal(["First", "Second"], await board.TitlesAsync("To do"));
        var card = await board.CardAsync("Second");
        Assert.Equal(("", null, 0), (card.Description, card.Due, card.ChecklistTotal));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(200, true)]
    [InlineData(201, false)]
    public async Task A_card_title_has_1_to_200_characters(int length, bool accepted)
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var listId = (await board.ListAsync("To do")).Id;

        var response = await board.Owner.SendAsync(
            HttpMethod.Post, $"{board.Url}/lists/{listId}/cards", new CreateCardRequest(new string('a', length)));

        Assert.Equal(accepted ? HttpStatusCode.Created : HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(accepted ? 1 : 0, (await board.ListAsync("To do")).Cards.Count);
    }

    [Fact]
    public async Task Cards_added_to_one_list_at_the_same_time_all_keep_a_place_of_their_own()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var listId = (await board.ListAsync("To do")).Id;

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => board.Owner.SendAsync(
            HttpMethod.Post, $"{board.Url}/lists/{listId}/cards", new CreateCardRequest($"Card {i}"))));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        await board.AddCardAsync("To do", "Last");
        var titles = await board.TitlesAsync("To do");
        Assert.Equal(9, titles.Count);
        Assert.Equal("Last", titles[^1]);
    }
}

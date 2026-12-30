using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Api.Tests;

public class BoardViewTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static async Task<Guid> SeededBoardId(HttpClient client) =>
        (await client.GetFromJsonAsync<BoardSummary[]>("/api/boards"))!.Single(b => b.Name == "Website relaunch").Id;

    [Fact]
    public async Task The_seeded_Board_has_its_Owner_Member_Lists_and_Cards_in_order()
    {
        var client = await app.SignInAsync(TaskBoardApp.Bob);

        var board = (await client.GetFromJsonAsync<BoardDetails>($"/api/boards/{await SeededBoardId(client)}"))!;

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal([("Alice Berg", true), ("Bob Lind", false)], board.Members.Select(m => (m.Name, m.IsOwner)));
        Assert.Equal(
            [
                "Backlog: Write the redirect map | Choose an analytics tool | Collect customer quotes",
                "In progress: Design the pricing page | Move the blog to the new CMS",
                "Review: Accessibility audit | Contact form with spam filter",
                "Done: Set up the staging environment",
            ],
            board.Lists.Select(l => $"{l.Name}: {string.Join(" | ", l.Cards.Select(c => c.Title))}"));
    }

    [Fact]
    public async Task A_Card_on_the_Board_comes_with_its_description_for_the_filter()
    {
        var client = await app.SignInAsync();
        var boardUrl = $"/api/boards/{await SeededBoardId(client)}";
        var list = (await client.GetFromJsonAsync<BoardDetails>(boardUrl))!.Lists[0];
        var cardUrl = $"{boardUrl}/cards/{list.Cards[0].Id}";
        var fields = (await client.GetFromJsonAsync<CardFields>(cardUrl))!;
        fields.Description = "Old addresses to new ones";
        (await client.PutAsJsonAsync(cardUrl, fields)).EnsureSuccessStatusCode();

        var board = (await client.GetFromJsonAsync<BoardDetails>(boardUrl))!;

        Assert.Equal("Old addresses to new ones", board.Lists[0].Cards[0].Description);
    }

    [Fact]
    public async Task A_non_Member_gets_the_same_answer_as_for_a_Board_that_does_not_exist()
    {
        var boardId = await SeededBoardId(await app.SignInAsync());
        var carol = await app.SignInAsync(TaskBoardApp.Carol);

        var theirs = await carol.GetAsync($"/api/boards/{boardId}");
        var missing = await carol.GetAsync($"/api/boards/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, theirs.StatusCode);
        Assert.Equal(missing.StatusCode, theirs.StatusCode);
        Assert.Equal(await missing.Content.ReadAsStringAsync(), await theirs.Content.ReadAsStringAsync());
    }
}

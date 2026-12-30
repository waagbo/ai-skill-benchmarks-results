using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class BoardTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_board_belongs_to_its_creator_and_has_five_labels_and_no_lists()
    {
        using var bob = await app.SignInAsync("bob@example.test");
        var name = $"Roadmap {Guid.NewGuid():N}";

        var response = await bob.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"  {name}  "), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var summary = (await response.Content.ReadFromJsonAsync<BoardSummary>(Ct))!;
        Assert.Equal(name, summary.Name);
        var board = (await bob.GetFromJsonAsync<BoardDetail>($"/api/boards/{summary.Id}", Ct))!;
        Assert.Equal(BoardRole.Owner, board.Role);
        Assert.Equal(["Content", "Design", "Development", "Marketing", "Research"], board.Labels.Select(l => l.Name));
        Assert.Empty(board.Lists);
        Assert.Contains(summary, (await bob.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Ct))!);
    }

    [Fact]
    public async Task A_new_board_is_not_visible_to_others()
    {
        using var bob = await app.SignInAsync("bob@example.test");
        using var alice = await app.SignInAsync("alice@example.test");
        var board = await app.CreateBoardAsync(bob);

        var response = await alice.GetAsync($"/api/boards/{board.Id}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(100, HttpStatusCode.Created)]
    [InlineData(101, HttpStatusCode.BadRequest)]
    public async Task A_board_name_has_1_to_100_characters(int length, HttpStatusCode expected)
    {
        using var bob = await app.SignInAsync("bob@example.test");

        var response = await bob.PostAsJsonAsync("/api/boards", new CreateBoardRequest(new string('a', length)), Ct);

        Assert.Equal(expected, response.StatusCode);
    }
}

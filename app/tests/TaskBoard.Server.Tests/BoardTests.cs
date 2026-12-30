using System.Net;
using System.Net.Http.Json;
using TaskBoard.Data.Tests;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

public class BoardTests(PostgresFixture postgres) : ServerTest(postgres)
{
    [Fact]
    public async Task Users_see_their_boards_with_their_role()
    {
        Assert.Equal(
            [new BoardSummary(BoardId, "Website relaunch", BoardRole.Member)],
            await GetAsync<List<BoardSummary>>(Bob, "/api/boards"));
        Assert.Empty(await GetAsync<List<BoardSummary>>(Carol, "/api/boards"));
    }

    [Fact]
    public async Task A_board_shows_its_members_labels_lists_and_cards()
    {
        var board = await GetAsync<BoardDetails>(Bob, Url());

        Assert.Equal(("Website relaunch", BoardRole.Member), (board.Name, board.Role));
        Assert.Equal(
            [("Alice Berg", "alice@example.test", BoardRole.Owner), ("Bob Lind", "bob@example.test", BoardRole.Member)],
            board.Members.Select(m => (m.DisplayName, m.Email, m.Role)));
        Assert.Equal(["Content", "Design", "Development", "Marketing", "Research"], board.Labels.Select(l => l.Name));
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal([3, 2, 2, 1], board.Lists.Select(l => l.Cards.Count));

        var blog = board.Lists[1].Cards[1];
        Assert.Equal("Move the blog to the new CMS", blog.Title);
        Assert.Equal(DateOnly.FromDateTime(DateTime.Today).AddDays(-1), blog.DueDate);
        Assert.Equal((6, 9), (blog.ChecklistDone, blog.ChecklistTotal));
        Assert.Equal(["Development", "Content"], blog.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name));
        Assert.Equal(board.Members.Select(m => m.UserId), blog.AssigneeIds);

        // The text filter searches the description, so the board carries it.
        Assert.StartsWith("Show the three plans", board.Lists[1].Cards[0].Description);
    }

    [Fact]
    public async Task A_new_board_is_owned_by_its_creator_and_has_the_labels_of_the_design_but_no_lists()
    {
        var response = await Carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("  Summer party "), Cancel);

        await AssertStatusAsync(HttpStatusCode.Created, response);
        var summary = await ReadAsync<BoardSummary>(response);
        Assert.Equal(("Summer party", BoardRole.Owner), (summary.Name, summary.Role));
        var board = await GetAsync<BoardDetails>(Carol, $"/api/boards/{summary.Id}");
        Assert.Equal("Carol Dahl", Assert.Single(board.Members).DisplayName);
        Assert.Equal(5, board.Labels.Count);
        Assert.Empty(board.Lists);
        await AssertStatusAsync(HttpStatusCode.NotFound, await Alice.GetAsync($"/api/boards/{summary.Id}", Cancel));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901")]
    public async Task A_board_needs_a_name_that_fits(string? name)
    {
        var response = await Alice.PostAsJsonAsync("/api/boards", new { name }, Cancel);

        await AssertStatusAsync(HttpStatusCode.BadRequest, response);
        Assert.Contains("Name", await response.Content.ReadAsStringAsync(Cancel));
        Assert.Single(await GetAsync<List<BoardSummary>>(Alice, "/api/boards"));
    }

    [Fact]
    public async Task A_deleted_board_is_gone_for_everyone_but_its_rows_stay()
    {
        await AssertStatusAsync(HttpStatusCode.NoContent, await Alice.DeleteAsync(Url(), Cancel));

        foreach (var client in new[] { Alice, Bob })
        {
            Assert.Empty(await GetAsync<List<BoardSummary>>(client, "/api/boards"));
            await AssertStatusAsync(HttpStatusCode.NotFound, await client.GetAsync(Url(), Cancel));
        }

        await using var db = PostgresFixture.Connect(ConnectionString);
        Assert.NotNull(Assert.Single(db.Boards).DeletedAt);
        Assert.Equal(8, db.Cards.Count());
    }
}

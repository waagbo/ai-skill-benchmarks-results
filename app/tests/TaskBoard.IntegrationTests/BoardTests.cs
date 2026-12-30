using System.Net;
using System.Net.Http.Json;

using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class BoardTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_board_belongs_to_its_creator_and_has_the_five_labels()
    {
        using var alice = await app.SignedInAsync(Api.Alice);

        var board = await alice.CreateBoardAsync("Alice's plans");

        var detail = await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{board.Id}", Ct);
        Assert.Equal(BoardRole.Owner, detail!.Role);
        Assert.Equal(["Content", "Design", "Development", "Marketing", "Research"], detail.Labels.Select(l => l.Name));
        Assert.Contains(board.Id, (await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", Ct))!.Select(b => b.Id));
    }

    [Fact]
    public async Task A_non_member_neither_lists_nor_reads_the_board()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.CreateBoardAsync("Private");
        using var carol = await app.SignedInAsync(Api.Carol);

        Assert.DoesNotContain(board.Id, (await carol.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", Ct))!.Select(b => b.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await carol.GetAsync($"/api/boards/{board.Id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task A_board_needs_a_name()
    {
        using var alice = await app.SignedInAsync(Api.Alice);

        var response = await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest("  "), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

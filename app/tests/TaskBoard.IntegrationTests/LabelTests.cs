using System.Net;
using System.Net.Http.Json;

using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class LabelTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Labels_are_added_and_renamed_with_names_unique_on_the_board_ignoring_case()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.CreateBoardAsync("Labels");
        var url = $"/api/boards/{board.Id}/labels";

        (await alice.PostAsJsonAsync(url, new LabelRequest("Urgent", LabelColor.Pink), Ct)).EnsureSuccessStatusCode();
        var duplicate = await alice.PostAsJsonAsync(url, new LabelRequest("URGENT", LabelColor.Blue), Ct);
        var urgent = (await alice.BoardAsync(board.Id)).Labels.Single(l => l.Name == "Urgent");
        var clash = await alice.PutAsJsonAsync($"/api/labels/{urgent.Id}", new LabelRequest("design", LabelColor.Pink), Ct);
        var recased = await alice.PutAsJsonAsync($"/api/labels/{urgent.Id}", new LabelRequest("urgent", LabelColor.Teal), Ct);
        var unknownColor = await alice.PostAsJsonAsync(url, new LabelRequest("Odd", (LabelColor)9), Ct);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknownColor.StatusCode);
        recased.EnsureSuccessStatusCode();
        Assert.Contains((await alice.BoardAsync(board.Id)).Labels, l => l.Name == "urgent" && l.Color == LabelColor.Teal);
        using var carol = await app.SignedInAsync(Api.Carol);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsJsonAsync(url, new LabelRequest("x", LabelColor.Blue), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PutAsJsonAsync($"/api/labels/{urgent.Id}", new LabelRequest("x", LabelColor.Blue), Ct)).StatusCode);
    }
}

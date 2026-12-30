using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Auth;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Labels;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Boards;

public class CreateAndDeleteBoardTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_new_board_has_its_creator_as_owner_and_member_the_reference_labels_and_no_lists()
    {
        using var carol = await app.SignedInAsync(SeedUsers.Carol);
        var me = await carol.GetJsonAsync<CurrentUser>(ApiRoutes.CurrentUser);

        var created = await carol.CreateBoardAsync("Office move");

        var board = await carol.GetJsonAsync<BoardDetails>(ApiRoutes.BoardById(created.Id));
        Assert.Equal("Office move", board!.Name);
        Assert.Equal(me!.Id, board.OwnerId);
        Assert.Equal([new BoardMember(me.Id, "Carol Dahl")], board.Members);
        Assert.Equal(
            [
                ("Content", LabelColor.Purple),
                ("Design", LabelColor.Orange),
                ("Development", LabelColor.Blue),
                ("Marketing", LabelColor.Pink),
                ("Research", LabelColor.Teal),
            ],
            board.Labels.Select(label => (label.Name, label.Color)));
        Assert.Empty(board.Lists);
        Assert.Contains(created, (await carol.GetJsonAsync<BoardSummary[]>(ApiRoutes.Boards))!);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task A_board_needs_a_name(string? name)
    {
        using var carol = await app.SignedInAsync(SeedUsers.Carol);
        var before = await carol.GetJsonAsync<BoardSummary[]>(ApiRoutes.Boards);

        using var response = await carol.PostAsync(ApiRoutes.Boards, new CreateBoardRequest(name));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(before, await carol.GetJsonAsync<BoardSummary[]>(ApiRoutes.Boards));
    }

    [Fact]
    public async Task The_overview_is_ordered_by_name_and_names_lose_surrounding_spaces()
    {
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        await bob.CreateBoardAsync("Zebra crossing");
        await bob.CreateBoardAsync("  Annual report  ");
        await bob.CreateBoardAsync("moving day");

        var boards = await bob.GetJsonAsync<BoardSummary[]>(ApiRoutes.Boards);

        Assert.Equal(
            ["Annual report", "moving day", "Zebra crossing"],
            boards!.Select(board => board.Name).Intersect(["Annual report", "moving day", "Zebra crossing"]));
    }

    [Fact]
    public async Task Only_the_owner_can_delete_a_board_which_is_then_gone_for_every_member()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        using var carol = await app.SignedInAsync(SeedUsers.Carol);
        var seeded = (await alice.GetJsonAsync<BoardSummary[]>(ApiRoutes.Boards))!
            .Single(board => board.Name == "Website relaunch");
        var route = ApiRoutes.BoardById(seeded.Id);

        await AssertStatusAsync(HttpStatusCode.Forbidden, bob.SendAsync(HttpMethod.Delete, route));
        await AssertStatusAsync(HttpStatusCode.NotFound, carol.SendAsync(HttpMethod.Delete, route));
        await AssertStatusAsync(HttpStatusCode.OK, bob.GetAsync(route));

        await AssertStatusAsync(HttpStatusCode.NoContent, alice.SendAsync(HttpMethod.Delete, route));

        foreach (var member in new[] { alice, bob })
        {
            Assert.DoesNotContain(seeded, (await member.GetJsonAsync<BoardSummary[]>(ApiRoutes.Boards))!);
            await AssertStatusAsync(HttpStatusCode.NotFound, member.GetAsync(route));
            await AssertStatusAsync(HttpStatusCode.NotFound, member.SendAsync(HttpMethod.Delete, route));
        }
    }
}

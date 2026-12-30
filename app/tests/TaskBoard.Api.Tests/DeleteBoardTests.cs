using System.Net;
using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;
using static TaskBoard.Api.Tests.BoardSteps;

namespace TaskBoard.Api.Tests;

/// <summary>The Owner deletes a board: it disappears for everyone, and what it holds is kept (ADR 0002).</summary>
public class DeleteBoardTests(TaskBoardApp app)
{
    [Fact]
    public async Task A_board_that_the_Owner_deletes_disappears_for_everyone()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        var other = await NewBoardAsync(owner);
        using var member = await app.JoinAsync(board);
        var list = await NewListAsync(owner, board, "To do");
        var card = await NewCardAsync(owner, board, list, "A card");

        var answer = await DeleteAsync(owner, board);

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        Assert.Equal([other], (await owner.ReadAsync<BoardSummary[]>(ApiRoutes.Boards)).Select(b => b.Id));
        Assert.Empty(await member.ReadAsync<BoardSummary[]>(ApiRoutes.Boards));
        foreach (var user in new[] { owner, member })
        {
            HttpResponseMessage[] answers =
            [
                await user.GetAsync(ApiRoutes.Board(board)),
                await user.GetAsync(ApiRoutes.Card(board, card)),
                await user.GetAsync(ApiRoutes.ArchivedCards(board)),
                await user.GetAsync(ApiRoutes.Members(board)),
                await user.PostAsync(ApiRoutes.Cards(board, list), new NewCardRequest(Guid.NewGuid(), "Late")),
                await DeleteAsync(user, board),
            ];
            Assert.All(answers, late => Assert.Equal(HttpStatusCode.NotFound, late.StatusCode));
        }
    }

    [Fact]
    public async Task The_rows_of_a_deleted_board_stay()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        var list = await NewListAsync(owner, board, "To do");
        await NewCardAsync(owner, board, list, "A card");
        // No screen brings a deleted board back, so only the database can show what it keeps.
        var rows =
            $"""
            select concat_ws(' ',
                (select count(*) from "Boards" where "Id" = '{board}'),
                (select count(*) from "BoardMembers" where "BoardId" = '{board}'),
                (select count(*) from "Labels" where "BoardId" = '{board}'),
                (select count(*) from "Lists" where "BoardId" = '{board}' and "ArchivedAt" is null),
                (select count(*) from "Cards" where "ListId" = '{list}' and "ArchivedAt" is null))
            """;

        await DeleteAsync(owner, board);

        Assert.Equal("1 1 5 1 1", await app.SqlAsync(rows));
    }

    [Fact]
    public async Task A_board_tells_each_member_their_role_so_that_its_menu_offers_no_more()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        using var member = await app.JoinAsync(board);

        var asOwner = await owner.ReadAsync<BoardDetails>(ApiRoutes.Board(board));
        var asMember = await member.ReadAsync<BoardDetails>(ApiRoutes.Board(board));

        Assert.Equal((BoardRole.Owner, BoardRole.Member), (asOwner.Role, asMember.Role));
    }

    [Fact]
    public async Task Only_the_Owner_deletes_a_board()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        using var member = await app.JoinAsync(board);
        // An Owner, but of another board.
        using var stranger = await app.SignInNewUserAsync();
        await NewBoardAsync(stranger);

        var byMember = await DeleteAsync(member, board);
        var byStranger = await DeleteAsync(stranger, board);
        var forged = await owner.SendAsync(HttpMethod.Delete, ApiRoutes.Board(board), token: "forged");

        Assert.Equal(
            (HttpStatusCode.Forbidden, "Only the Owner of this board can do this."),
            (byMember.StatusCode, await ReasonAsync(byMember)));
        Assert.Equal(HttpStatusCode.NotFound, byStranger.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        Assert.Equal(board, Assert.Single(await member.ReadAsync<BoardSummary[]>(ApiRoutes.Boards)).Id);
    }

    private static Task<HttpResponseMessage> DeleteAsync(Browser user, Guid board) =>
        ChangeAsync(user, HttpMethod.Delete, ApiRoutes.Board(board));
}

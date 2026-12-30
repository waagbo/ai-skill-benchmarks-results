using System.Net;
using TaskBoard.Api.Tests.Support;

namespace TaskBoard.Api.Tests.Members;

public sealed class AssignMemberTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Theory]
    [InlineData(Seed.Alice)]
    [InlineData(Seed.Bob)]
    public async Task A_member_assigns_and_unassigns_members(string email)
    {
        var session = await app.SignInAsync(email);
        var (board, list, card) = await session.NewCardAsync();
        string[] both = [board.UserId("Alice Berg"), board.UserId("Bob Lind")];

        var assigned = await session.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with { AssigneeIds = both });

        Assert.Equal(HttpStatusCode.NoContent, assigned.StatusCode);
        var after = (await session.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal(both, after.AssigneeIds);
        Assert.Equal(card.Version + 1, after.Version);

        // Saved as it is, the order of the ids being of no account.
        await session.SaveCardAsync(board.Id, card.Id, list.Unchanged(after) with { AssigneeIds = [both[1], both[0]] });
        Assert.Equal(after.Version, (await session.FindCardAsync(board.Id, card.Id)).Card.Version);

        await session.SaveCardAsync(board.Id, card.Id, list.Unchanged(after) with { AssigneeIds = [both[1]] });
        var last = (await session.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal([both[1]], last.AssigneeIds);
        Assert.Equal(after.Version + 1, last.Version);
    }

    [Fact]
    public async Task Only_members_of_the_board_can_be_assigned()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var carol = await app.SignInAsync(Seed.Carol);
        var (board, list, card) = await alice.NewCardAsync();
        var carolsId = (await carol.CreateBoardAsync("Carol's")).UserId("Carol Dahl");

        foreach (var id in new[] { carolsId, "no-such-user" })
        {
            var response = await alice.SaveCardAsync(board.Id, card.Id,
                list.Unchanged(card) with { Title = "Changed", AssigneeIds = [id] });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var after = (await alice.FindCardAsync(board.Id, card.Id)).Card;
        Assert.Equal((card.Title, card.Version), (after.Title, after.Version));
        Assert.Empty(after.AssigneeIds);
    }

    [Fact]
    public async Task A_stale_save_does_not_change_the_assignees()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var (board, list, card) = await alice.NewCardAsync();
        var bobsId = board.UserId("Bob Lind");
        (await bob.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with { AssigneeIds = [bobsId] })).EnsureSuccessStatusCode();

        var response = await alice.SaveCardAsync(board.Id, card.Id,
            list.Unchanged(card) with { AssigneeIds = [board.UserId("Alice Berg")] });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal([bobsId], (await alice.FindCardAsync(board.Id, card.Id)).Card.AssigneeIds);
    }

    [Fact]
    public async Task A_member_removed_while_being_assigned_does_not_stay_assigned()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var boardId = (await alice.SeededBoardAsync()).Id;

        for (var round = 0; round < 20; round++)
        {
            (await alice.AddMemberAsync(boardId, Seed.Carol)).EnsureSuccessStatusCode();
            var (current, list, card) = await alice.NewCardAsync();
            var carolsId = current.UserId("Carol Dahl");

            var save = alice.SaveCardAsync(current.Id, card.Id, list.Unchanged(card) with { AssigneeIds = [carolsId] });
            var remove = alice.RemoveMemberAsync(current.Id, carolsId);
            await Task.WhenAll(save, remove);

            Assert.Equal(HttpStatusCode.NoContent, (await remove).StatusCode);
            Assert.Contains((await save).StatusCode, new[] { HttpStatusCode.NoContent, HttpStatusCode.BadRequest, HttpStatusCode.Conflict });
            Assert.Empty((await alice.FindCardAsync(current.Id, card.Id)).Card.AssigneeIds);
        }
    }
}

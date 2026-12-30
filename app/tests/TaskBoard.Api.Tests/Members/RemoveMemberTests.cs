using System.Net;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;

namespace TaskBoard.Api.Tests.Members;

public sealed class RemoveMemberTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_removed_member_loses_access_and_is_unassigned_from_the_boards_cards()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var before = await alice.SeededBoardAsync();
        var bobId = before.UserId("Bob Lind");
        var cardsBefore = before.Lists.SelectMany(l => l.Cards).ToList();

        var response = await alice.RemoveMemberAsync(before.Id, bobId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{before.Id}")).StatusCode);
        Assert.DoesNotContain(await bob.BoardsAsync(), b => b.Id == before.Id);
        var after = await alice.SeededBoardAsync();
        Assert.Equal(["Alice Berg"], after.Members.Select(m => m.Name));
        foreach (var (old, card) in cardsBefore.Zip(after.Lists.SelectMany(l => l.Cards)))
        {
            Assert.Equal(old.AssigneeIds.Where(id => id != bobId), card.AssigneeIds);
            // Losing an Assignee is a change to the Card; other Cards are left alone.
            Assert.Equal(old.Version + (old.AssigneeIds.Contains(bobId) ? 1 : 0), card.Version);
        }

        // Adding them again does not bring the assignments back.
        (await alice.AddMemberAsync(before.Id, Seed.Bob)).EnsureSuccessStatusCode();
        Assert.DoesNotContain((await bob.BoardAsync(before.Id)).Lists.SelectMany(l => l.Cards), c => c.AssigneeIds.Contains(bobId));
    }

    [Fact]
    public async Task A_removed_member_is_unassigned_from_archived_cards_too()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var (board, list, card) = await alice.ListWithOneCardAsync();
        (await alice.AddMemberAsync(board.Id, Seed.Bob)).EnsureSuccessStatusCode();
        var bobId = (await alice.BoardAsync(board.Id)).UserId("Bob Lind");
        (await alice.SaveCardAsync(board.Id, card.Id, list.Unchanged(card) with { AssigneeIds = [bobId] })).EnsureSuccessStatusCode();
        Assert.Equal([bobId], (await alice.FindCardAsync(board.Id, card.Id)).Card.AssigneeIds);
        (await alice.ArchiveCardAsync(board.Id, card.Id)).EnsureSuccessStatusCode();

        (await alice.RemoveMemberAsync(board.Id, bobId)).EnsureSuccessStatusCode();
        (await alice.RestoreCardAsync(board.Id, card.Id)).EnsureSuccessStatusCode();

        Assert.Empty((await alice.FindCardAsync(board.Id, card.Id)).Card.AssigneeIds);
    }
}

// Its own class, and so its own database: both need the seeded Board with Bob on it.
public sealed class RemoveMemberPermissionTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Only_the_owner_can_remove_members_and_the_owner_stays()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var carol = await app.SignInAsync(Seed.Carol);
        var board = await alice.SeededBoardAsync();
        var (aliceId, bobId) = (board.UserId("Alice Berg"), board.UserId("Bob Lind"));

        Assert.Equal(HttpStatusCode.Forbidden, (await bob.RemoveMemberAsync(board.Id, aliceId)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.RemoveMemberAsync(board.Id, bobId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.RemoveMemberAsync(board.Id, bobId)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewSession().RemoveMemberAsync(board.Id, bobId)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.RemoveMemberAsync(board.Id, aliceId)).StatusCode);

        Assert.Equal(2, (await alice.BoardAsync(board.Id)).Members.Count);
    }
}

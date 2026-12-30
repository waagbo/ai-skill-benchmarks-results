using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Auth;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Lists;
using TaskBoard.Contracts.Members;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Members;

// Most tests work on a board of their own, so that they know every member and card there is.
public class MemberTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_card_can_have_several_assignees_who_can_be_unassigned()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.SeededBoardIdAsync();
        var board = await alice.ReadBoardAsync(boardId);
        var everyone = board.Members.Select(m => m.UserId).Order().ToArray();
        var card = await alice.AddCardAsync(boardId, board.Lists[0].Id, "Shared work");

        await SaveAssigneesAsync(alice, boardId, card, everyone);

        var assigned = await alice.OpenAsync(boardId, card);
        Assert.Equal(everyone, assigned.AssigneeIds.Order());
        Assert.Equal(everyone, (await SummaryAsync(alice, boardId, card)).AssigneeIds.Order());

        // The same people in another order are not a change.
        await SaveAssigneesAsync(alice, boardId, card, [.. everyone.Reverse()]);
        Assert.Equal(assigned.Version, (await alice.OpenAsync(boardId, card)).Version);

        await SaveAssigneesAsync(alice, boardId, card, []);
        Assert.Empty((await alice.OpenAsync(boardId, card)).AssigneeIds);
    }

    [Fact]
    public async Task Only_members_of_the_board_can_be_assigned()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var carol = await app.SignedInAsync(SeedUsers.Carol);
        var carolId = (await carol.GetJsonAsync<CurrentUser>(ApiRoutes.CurrentUser))!.Id;
        var boardId = await alice.SeededBoardIdAsync();
        var board = await alice.ReadBoardAsync(boardId);
        var card = await alice.AddCardAsync(boardId, board.Lists[0].Id, "Members only");
        var opened = await alice.OpenAsync(boardId, card);

        foreach (var assignees in new Guid[]?[] { [board.OwnerId, carolId], [Guid.NewGuid()], null })
        {
            var request = opened.ToSaveRequest();
            request.Title = "Changed with them";
            request.AssigneeIds = assignees!;
            using var response = await alice.SaveAsync(boardId, card, request);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var stored = await alice.OpenAsync(boardId, card);
        Assert.Equal(("Members only", opened.Version), (stored.Title, stored.Version));
        Assert.Empty(stored.AssigneeIds);
    }

    [Fact]
    public async Task A_change_of_assignees_by_someone_else_makes_an_older_save_be_refused()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var boardId = await alice.SeededBoardIdAsync();
        var board = await alice.ReadBoardAsync(boardId);
        var card = await alice.AddCardAsync(boardId, board.Lists[0].Id, "Who does this");
        var opened = await alice.OpenAsync(boardId, card);
        await SaveAssigneesAsync(bob, boardId, card, [board.OwnerId]);

        var request = opened.ToSaveRequest();
        request.Title = "Alice's title";
        using var response = await alice.SaveAsync(boardId, card, request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var stored = await alice.OpenAsync(boardId, card);
        Assert.Equal("Who does this", stored.Title);
        Assert.Equal([board.OwnerId], stored.AssigneeIds);
    }

    [Fact]
    public async Task The_owner_adds_an_existing_user_by_email_address_who_can_then_use_the_board()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var carol = await app.SignedInAsync(SeedUsers.Carol);
        var boardId = await alice.NewBoardAsync();

        using var response = await AddMemberAsync(alice, boardId, "  CAROL@example.test ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var board = await carol.ReadBoardAsync(boardId);
        Assert.Equal(["Alice Berg", "Carol Dahl"], board.Members.Select(m => m.DisplayName));
        Assert.Contains((await carol.GetJsonAsync<BoardSummary[]>(ApiRoutes.Boards))!, b => b.Id == boardId);
    }

    [Theory]
    [InlineData("nobody@example.test", HttpStatusCode.BadRequest)]
    [InlineData("", HttpStatusCode.BadRequest)]
    [InlineData(null, HttpStatusCode.BadRequest)]
    [InlineData("Bob@Example.test", HttpStatusCode.Conflict)]
    [InlineData(SeedUsers.Alice, HttpStatusCode.Conflict)]
    public async Task An_unknown_address_and_someone_already_a_member_are_told_apart(string? email, HttpStatusCode expected)
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        var boardId = await alice.SeededBoardIdAsync();

        using var response = await AddMemberAsync(alice, boardId, email);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(2, (await alice.ReadBoardAsync(boardId)).Members.Length);
    }

    [Fact]
    public async Task A_removed_member_loses_the_board_and_is_unassigned_from_all_its_cards_including_archived_ones()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var bobId = (await bob.GetJsonAsync<CurrentUser>(ApiRoutes.CurrentUser))!.Id;
        var aliceId = (await alice.GetJsonAsync<CurrentUser>(ApiRoutes.CurrentUser))!.Id;
        var seededId = await alice.SeededBoardIdAsync();
        var seededBefore = await AssigneesAsync(alice, seededId);

        var boardId = await alice.NewBoardAsync();
        using var added = await AddMemberAsync(alice, boardId, SeedUsers.Bob);
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        using var list = await alice.PostAsync(ApiRoutes.ListsOf(boardId), new AddListRequest("Doing"));
        Assert.Equal(HttpStatusCode.Created, list.StatusCode);
        var listId = (await alice.ReadBoardAsync(boardId)).Lists[0].Id;
        var current = await alice.AddCardAsync(boardId, listId, "Current");
        var archived = await alice.AddCardAsync(boardId, listId, "Archived");
        var untouched = await alice.AddCardAsync(boardId, listId, "Not Bob's");
        await SaveAssigneesAsync(alice, boardId, current, [aliceId, bobId]);
        await SaveAssigneesAsync(alice, boardId, archived, [bobId]);
        await SaveAssigneesAsync(alice, boardId, untouched, [aliceId]);
        var opened = await alice.OpenAsync(boardId, current);
        var openedUntouched = await alice.OpenAsync(boardId, untouched);
        using var archive = await alice.PostAsync(
            ApiRoutes.CardArchiveById(boardId, archived),
            new ArchiveCardRequest((await alice.OpenAsync(boardId, archived)).Version));
        Assert.Equal(HttpStatusCode.NoContent, archive.StatusCode);

        using var response = await RemoveMemberAsync(alice, boardId, bobId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["Alice Berg"], (await alice.ReadBoardAsync(boardId)).Members.Select(m => m.DisplayName));
        Assert.Equal([aliceId], (await alice.OpenAsync(boardId, current)).AssigneeIds);
        using var restore = await alice.PostAsync(ApiRoutes.CardRestoreById(boardId, archived));
        Assert.Equal(HttpStatusCode.NoContent, restore.StatusCode);
        Assert.Empty((await alice.OpenAsync(boardId, archived)).AssigneeIds);

        // A change of assignees is a change of the card, so a dialog opened before it cannot overwrite it.
        using var stale = await alice.SaveAsync(boardId, current, opened.ToSaveRequest());
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(openedUntouched.Version, (await alice.OpenAsync(boardId, untouched)).Version);

        // Bob is now a stranger to this board, and only to this one.
        using var read = await bob.GetAsync(ApiRoutes.BoardById(boardId));
        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        using var add = await bob.PostAsync(ApiRoutes.CardsOfBoard(boardId), new AddCardRequest(listId, "Back again"));
        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.DoesNotContain((await bob.GetJsonAsync<BoardSummary[]>(ApiRoutes.Boards))!, b => b.Id == boardId);
        Assert.Equal(seededBefore, await AssigneesAsync(alice, seededId));

        using var again = await RemoveMemberAsync(alice, boardId, bobId);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
    }

    [Fact]
    public async Task Only_the_owner_adds_and_removes_members_and_the_owner_cannot_be_removed()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        using var carol = await app.SignedInAsync(SeedUsers.Carol);
        var boardId = await alice.SeededBoardIdAsync();
        var before = await alice.ReadBoardAsync(boardId);
        var bobId = before.Members.Single(m => m.DisplayName == "Bob Lind").UserId;

        await AssertStatusAsync(HttpStatusCode.Forbidden, AddMemberAsync(bob, boardId, SeedUsers.Carol));
        await AssertStatusAsync(HttpStatusCode.Forbidden, RemoveMemberAsync(bob, boardId, before.OwnerId));
        // Not even themselves: members cannot leave on their own.
        await AssertStatusAsync(HttpStatusCode.Forbidden, RemoveMemberAsync(bob, boardId, bobId));
        await AssertStatusAsync(HttpStatusCode.NotFound, AddMemberAsync(carol, boardId, SeedUsers.Carol));
        await AssertStatusAsync(HttpStatusCode.NotFound, RemoveMemberAsync(carol, boardId, bobId));
        await AssertStatusAsync(HttpStatusCode.BadRequest, RemoveMemberAsync(alice, boardId, before.OwnerId));

        var after = await alice.ReadBoardAsync(boardId);
        Assert.Equal(before.OwnerId, after.OwnerId);
        Assert.Equal(before.Members, after.Members);
    }

    [Fact]
    public async Task A_change_still_waiting_when_its_member_is_removed_is_refused()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var bob = await app.SignedInAsync(SeedUsers.Bob);
        var bobId = (await bob.GetJsonAsync<CurrentUser>(ApiRoutes.CurrentUser))!.Id;
        var boardId = await alice.NewBoardAsync();
        await AssertStatusAsync(HttpStatusCode.Created, AddMemberAsync(alice, boardId, SeedUsers.Bob));
        var list = await alice.AddListAsync(boardId, "Doing");

        await using var board = await app.LockBoardAsync(boardId);
        var removal = RemoveMemberAsync(alice, boardId, bobId);
        await board.WaitForQueuedAsync(1);
        var add = bob.PostAsync(ApiRoutes.CardsOfBoard(boardId), new AddCardRequest(list.Id, "Too late"));
        await board.WaitForQueuedAsync(2);
        await board.ReleaseAsync();

        await AssertStatusAsync(HttpStatusCode.NoContent, removal);
        await AssertStatusAsync(HttpStatusCode.NotFound, add);
        Assert.Empty((await alice.ReadBoardAsync(boardId)).Lists[0].Cards);
    }

    private static Task<HttpResponseMessage> RemoveMemberAsync(Browser user, Guid boardId, Guid userId) =>
        user.SendAsync(HttpMethod.Delete, ApiRoutes.MemberById(boardId, userId));

    /// <summary>Every card of the board with who is assigned to it.</summary>
    private static async Task<string[]> AssigneesAsync(Browser user, Guid boardId) =>
        [.. (await user.ReadBoardAsync(boardId)).Lists.SelectMany(list => list.Cards)
            .Select(card => $"{card.Title}: {string.Join(" ", card.AssigneeIds.Order())}")];

    private static Task<HttpResponseMessage> AddMemberAsync(Browser user, Guid boardId, string? email) =>
        user.PostAsync(ApiRoutes.MembersOf(boardId), new AddMemberRequest(email));

    private static async Task SaveAssigneesAsync(Browser user, Guid boardId, Guid cardId, Guid[] assigneeIds)
    {
        var request = (await user.OpenAsync(boardId, cardId)).ToSaveRequest();
        request.AssigneeIds = assigneeIds;
        using var response = await user.SaveAsync(boardId, cardId, request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<CardSummary> SummaryAsync(Browser user, Guid boardId, Guid cardId) =>
        (await user.ReadBoardAsync(boardId)).Lists.SelectMany(list => list.Cards).Single(card => card.Id == cardId);
}

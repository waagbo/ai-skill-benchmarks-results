using System.Net;
using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;
using static TaskBoard.Api.Tests.BoardSteps;

namespace TaskBoard.Api.Tests;

/// <summary>Who is on a board: the Owner adds and removes, every member sees.</summary>
public class MemberTests(TaskBoardApp app)
{
    [Fact]
    public async Task The_Owner_adds_a_user_by_email_address_ignoring_case_and_outer_space()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        var email = await app.NewUserAsync();
        using var added = app.NewBrowser();
        await added.SignInAsync(email);

        var answer = await AddAsync(owner, board, $"  {email.ToUpperInvariant()} ");

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        Assert.Equal(board, Assert.Single(await added.ReadAsync<BoardSummary[]>(ApiRoutes.Boards)).Id);
        var members = await MembersAsync(added, board);
        Assert.Equal([BoardRole.Owner, BoardRole.Member], members.Members.Select(member => member.Role));
    }

    [Fact]
    public async Task Every_member_sees_the_members_and_only_the_Owner_their_addresses()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        var email = await app.NewUserAsync();
        using var member = app.NewBrowser();
        await member.SignInAsync(email);
        await AddAsync(owner, board, email);

        var asOwner = await MembersAsync(owner, board);
        var asMember = await MembersAsync(member, board);

        Assert.Equal((BoardRole.Owner, BoardRole.Member), (asOwner.Role, asMember.Role));
        Assert.Equal(email, asOwner.Members[1].Email);
        Assert.All(asOwner.Members, m => Assert.NotNull(m.Email));
        Assert.All(asMember.Members, m => Assert.Null(m.Email));
        Assert.Equal(asOwner.Members.Select(m => m.UserId), asMember.Members.Select(m => m.UserId));
    }

    [Theory]
    [InlineData("nobody@example.test", HttpStatusCode.BadRequest, "No user has this email address.")]
    [InlineData("not an address", HttpStatusCode.BadRequest, "No user has this email address.")]
    [InlineData("a\0b@example.test", HttpStatusCode.BadRequest, "No user has this email address.")]
    [InlineData("   ", HttpStatusCode.BadRequest, "Enter an email address.")]
    [InlineData(null, HttpStatusCode.BadRequest, "Enter an email address.")]
    [InlineData("member", HttpStatusCode.Conflict, "This user is already a member of this board.")]
    [InlineData("owner", HttpStatusCode.Conflict, "This user is already a member of this board.")]
    public async Task An_address_that_adds_nobody_says_why(string? address, HttpStatusCode status, string reason)
    {
        using var on = await ABoardWithAMemberAsync();
        address = address switch { "member" => $" {on.MemberEmail.ToUpperInvariant()}", "owner" => on.OwnerEmail, _ => address };
        var before = await on.RolesAsync();

        var answer = await AddAsync(on.Owner, on.Board, address);

        Assert.Equal((status, reason), (answer.StatusCode, await ReasonAsync(answer)));
        Assert.Equal(before, await on.RolesAsync());
    }

    [Fact]
    public async Task Added_twice_at_the_same_time_a_user_is_a_member_once_and_the_rest_are_told()
    {
        using var owner = await app.SignInNewUserAsync();
        var board = await NewBoardAsync(owner);
        var email = await app.NewUserAsync();
        var token = await owner.TokenAsync();

        var answers = await Task.WhenAll(Enumerable.Range(1, 8).Select(_ => owner.SendAsync(
            HttpMethod.Post, ApiRoutes.Members(board), new AddMemberRequest(email), token)));

        Assert.Equal(1, answers.Count(answer => answer.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(7, answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(2, (await MembersAsync(owner, board)).Members.Length);
    }

    [Fact]
    public async Task A_Member_cannot_add_or_remove_anyone_and_learns_nothing_about_addresses()
    {
        using var on = await ABoardWithAMemberAsync();
        var members = (await MembersAsync(on.Owner, on.Board)).Members;
        var before = await on.RolesAsync();
        var outsider = await app.NewUserAsync();

        HttpResponseMessage[] answers =
        [
            await AddAsync(on.Member, on.Board, outsider),
            // The same answer for an address that is nobody's, one that is a member's, and none.
            await AddAsync(on.Member, on.Board, "nobody@example.test"),
            await AddAsync(on.Member, on.Board, on.MemberEmail),
            await AddAsync(on.Member, on.Board, null),
            await RemoveAsync(on.Member, on.Board, members[0].UserId), // The Owner.
            await RemoveAsync(on.Member, on.Board, members[1].UserId), // Themselves.
            await RemoveAsync(on.Member, on.Board, Guid.NewGuid()),
        ];

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode));
        Assert.Equal(before, await on.RolesAsync());
    }

    [Fact]
    public async Task The_Owner_cannot_be_removed()
    {
        using var on = await ABoardWithAMemberAsync();
        var ownerId = (await MembersAsync(on.Owner, on.Board)).Members[0].UserId;
        var before = await on.RolesAsync();

        var answer = await RemoveAsync(on.Owner, on.Board, ownerId);

        Assert.Equal(
            (HttpStatusCode.BadRequest, "The Owner cannot be removed."),
            (answer.StatusCode, await ReasonAsync(answer)));
        Assert.Equal(before, await on.RolesAsync());
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_gets_404_from_every_member_route()
    {
        using var on = await ABoardWithAMemberAsync();
        var memberId = (await MembersAsync(on.Owner, on.Board)).Members[1].UserId;
        var before = await on.RolesAsync();
        // An Owner, but of another board.
        using var stranger = await app.SignInNewUserAsync();
        await NewBoardAsync(stranger);

        HttpResponseMessage[] answers =
        [
            await stranger.GetAsync(ApiRoutes.Members(on.Board)),
            await AddAsync(stranger, on.Board, on.MemberEmail),
            await AddAsync(stranger, on.Board, "nobody@example.test"),
            await RemoveAsync(stranger, on.Board, memberId),
            await stranger.GetAsync(ApiRoutes.Members(Guid.NewGuid())),
            await AddAsync(stranger, Guid.NewGuid(), on.MemberEmail),
        ];

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode));
        Assert.Equal(before, await on.RolesAsync());
    }

    [Fact]
    public async Task A_member_of_another_board_cannot_be_removed_through_this_one()
    {
        using var on = await ABoardWithAMemberAsync();
        using var other = await ABoardWithAMemberAsync();
        var theirs = (await MembersAsync(other.Owner, other.Board)).Members;
        var before = await other.RolesAsync();

        var member = await RemoveAsync(on.Owner, on.Board, theirs[1].UserId);
        var theirOwner = await RemoveAsync(on.Owner, on.Board, theirs[0].UserId);
        var unknown = await RemoveAsync(on.Owner, on.Board, Guid.NewGuid());

        Assert.All([member, theirOwner, unknown], answer => Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode));
        Assert.Equal("This user is not a member of this board.", await ReasonAsync(member));
        Assert.Equal(before, await other.RolesAsync());
    }

    [Fact]
    public async Task A_change_of_members_without_an_anti_forgery_token_is_refused_and_changes_nothing()
    {
        using var on = await ABoardWithAMemberAsync();
        var memberId = (await MembersAsync(on.Owner, on.Board)).Members[1].UserId;
        var before = await on.RolesAsync();
        var outsider = await app.NewUserAsync();

        var added = await on.Owner.SendAsync(
            HttpMethod.Post, ApiRoutes.Members(on.Board), new AddMemberRequest(outsider));
        var removed = await on.Owner.SendAsync(HttpMethod.Delete, ApiRoutes.Member(on.Board, memberId), token: "forged");

        Assert.All([added, removed], answer => Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode));
        Assert.Equal(before, await on.RolesAsync());
    }

    [Fact]
    public async Task A_removed_member_loses_access_at_their_next_request()
    {
        using var on = await ABoardWithAMemberAsync();
        var list = await NewListAsync(on.Member, on.Board, "To do");
        var card = await NewCardAsync(on.Member, on.Board, list, "A card");
        var read = await on.Member.ReadAsync<CardDetails>(ApiRoutes.Card(on.Board, card));
        var memberId = (await MembersAsync(on.Owner, on.Board)).Members[1].UserId;
        var token = await on.Member.TokenAsync();
        var outsider = await app.NewUserAsync();

        var removed = await RemoveAsync(on.Owner, on.Board, memberId);
        var again = await RemoveAsync(on.Owner, on.Board, memberId);

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Empty(await on.Member.ReadAsync<BoardSummary[]>(ApiRoutes.Boards));
        foreach (var route in new[]
                 {
                     ApiRoutes.Board(on.Board), ApiRoutes.Card(on.Board, card), ApiRoutes.Members(on.Board),
                 })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await on.Member.GetAsync(route)).StatusCode);
        }

        (HttpMethod, string, object?)[] writes =
        [
            (HttpMethod.Post, ApiRoutes.Lists(on.Board), new NewListRequest(Guid.NewGuid(), "Mine")),
            (HttpMethod.Put, ApiRoutes.List(on.Board, list), new NameRequest("Mine")),
            (HttpMethod.Post, ApiRoutes.ListMove(on.Board, list), new MoveListRequest(1)),
            (HttpMethod.Delete, ApiRoutes.List(on.Board, list), null),
            (HttpMethod.Post, ApiRoutes.Cards(on.Board, list), new NewCardRequest(Guid.NewGuid(), "Mine")),
            (HttpMethod.Put, ApiRoutes.Card(on.Board, card),
                new SaveCardRequest(read.Version, read.Content with { Title = "Mine" })),
            (HttpMethod.Post, ApiRoutes.CardMove(on.Board, card), new MoveCardRequest(read.Version, list, null)),
            (HttpMethod.Delete, ApiRoutes.Card(on.Board, card), null),
            (HttpMethod.Post, ApiRoutes.Labels(on.Board), new NewLabelRequest(Guid.NewGuid(), "Mine", LabelColor.Teal)),
            (HttpMethod.Put, ApiRoutes.Label(on.Board, read.Labels[0].Id), new NameRequest("Mine")),
            (HttpMethod.Post, ApiRoutes.Members(on.Board), new AddMemberRequest(outsider)),
            (HttpMethod.Delete, ApiRoutes.Member(on.Board, memberId), null),
        ];
        foreach (var (method, route, body) in writes)
        {
            var answer = await on.Member.SendAsync(method, route, body, token);
            Assert.True(answer.StatusCode == HttpStatusCode.NotFound, $"{method} {route}: {answer.StatusCode}");
        }

        Assert.Equal(["To do: A card"], await ShownAsync(on.Owner, on.Board));
        var kept = await on.Owner.ReadAsync<CardDetails>(ApiRoutes.Card(on.Board, card));
        Assert.Equal((read.Version, read.Content), (kept.Version, kept.Content));
        Assert.Equal(read.Labels, kept.Labels);
        Assert.Single(kept.Members);
    }

    [Fact]
    public async Task Assignments_are_hidden_survive_a_save_and_return_when_the_member_is_added_again()
    {
        using var on = await ABoardWithAMemberAsync();
        var (card, memberId) = await ACardAssignedToTheMemberAsync(on);

        await RemoveAsync(on.Owner, on.Board, memberId);

        Assert.Empty((await TileAsync(on, card)).Assignees);
        var hidden = await on.Owner.ReadAsync<CardDetails>(ApiRoutes.Card(on.Board, card));
        Assert.Empty(hidden.Content.AssigneeIds!);
        await SaveAsync(on, card, hidden, hidden.Content with { Title = "Renamed" });

        await AddAsync(on.Owner, on.Board, on.MemberEmail);

        Assert.Equal([memberId], (await TileAsync(on, card)).Assignees.Select(a => a.UserId));
        var back = await on.Owner.ReadAsync<CardDetails>(ApiRoutes.Card(on.Board, card));
        Assert.Equal(("Renamed", memberId), (back.Content.Title, Assert.Single(back.Content.AssigneeIds!)));
    }

    [Fact]
    public async Task A_save_from_before_the_member_was_added_again_keeps_their_assignment()
    {
        using var on = await ABoardWithAMemberAsync();
        var (card, memberId) = await ACardAssignedToTheMemberAsync(on);
        await RemoveAsync(on.Owner, on.Board, memberId);
        // Opened while they were not a member: the dialog does not offer them.
        var opened = await on.Owner.ReadAsync<CardDetails>(ApiRoutes.Card(on.Board, card));
        await AddAsync(on.Owner, on.Board, on.MemberEmail);

        await SaveAsync(on, card, opened, opened.Content with { Title = "Renamed" });

        Assert.Equal([memberId], (await TileAsync(on, card)).Assignees.Select(a => a.UserId));

        // Offered and left out, it comes off.
        var now = await on.Owner.ReadAsync<CardDetails>(ApiRoutes.Card(on.Board, card));
        await SaveAsync(on, card, now, now.Content with { AssigneeIds = [] });
        Assert.Empty((await TileAsync(on, card)).Assignees);
    }

    private async Task<Team> ABoardWithAMemberAsync()
    {
        var (ownerEmail, memberEmail) = (await app.NewUserAsync(), await app.NewUserAsync());
        var (owner, member) = (app.NewBrowser(), app.NewBrowser());
        await owner.SignInAsync(ownerEmail);
        await member.SignInAsync(memberEmail);
        var board = await NewBoardAsync(owner);
        Assert.Equal(HttpStatusCode.NoContent, (await AddAsync(owner, board, memberEmail)).StatusCode);
        return new Team(owner, ownerEmail, member, memberEmail, board);
    }

    private static async Task<(Guid Card, Guid Member)> ACardAssignedToTheMemberAsync(Team on)
    {
        var list = await NewListAsync(on.Owner, on.Board, "To do");
        var card = await NewCardAsync(on.Owner, on.Board, list, "A card");
        var opened = await on.Owner.ReadAsync<CardDetails>(ApiRoutes.Card(on.Board, card));
        var member = opened.Members[1].UserId;
        await SaveAsync(on, card, opened, opened.Content with { AssigneeIds = [member] });
        return (card, member);
    }

    // A save as the dialog sends it: with the members that it offered.
    private static async Task SaveAsync(Team on, Guid card, CardDetails read, CardContent content)
    {
        var answer = await ChangeAsync(on.Owner, HttpMethod.Put, ApiRoutes.Card(on.Board, card),
            new SaveCardRequest(read.Version, content, [.. read.Members.Select(m => m.UserId)]));
        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
    }

    private static async Task<CardSummary> TileAsync(Team on, Guid card) =>
        (await on.Owner.ReadAsync<BoardDetails>(ApiRoutes.Board(on.Board))).Lists
            .SelectMany(list => list.Cards).Single(tile => tile.Id == card);

    private static Task<HttpResponseMessage> AddAsync(Browser user, Guid board, string? email) =>
        ChangeAsync(user, HttpMethod.Post, ApiRoutes.Members(board), new AddMemberRequest(email));

    private static Task<HttpResponseMessage> RemoveAsync(Browser user, Guid board, Guid member) =>
        ChangeAsync(user, HttpMethod.Delete, ApiRoutes.Member(board, member));

    private static Task<BoardMembers> MembersAsync(Browser user, Guid board) =>
        user.ReadAsync<BoardMembers>(ApiRoutes.Members(board));

    private sealed record Team(Browser Owner, string OwnerEmail, Browser Member, string MemberEmail, Guid Board)
        : IDisposable
    {
        /// <summary>Who is on the board, with their roles, as the Owner reads it.</summary>
        public async Task<string[]> RolesAsync() =>
            [.. (await MembersAsync(Owner, Board)).Members.Select(member => $"{member.Email} {member.Role}")];

        public void Dispose()
        {
            Owner.Dispose();
            Member.Dispose();
        }
    }
}

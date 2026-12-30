using System.Net;
using TaskBoard.Contracts;
using TaskBoard.Rules;

namespace TaskBoard.Api.Tests;

public sealed class MemberTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_Owner_adds_a_User_by_email_who_can_then_open_the_Board()
    {
        var owner = await app.SignedInClientAsync(await app.CreateUserAsync("Olga Owner"));
        var email = await app.CreateUserAsync("Mia Member");
        var board = await owner.CreateBoardAsync();

        var added = await owner.AddMemberAsync(board.Id, $"  {email.ToUpperInvariant()} ");

        Assert.Equal(("Mia Member", BoardRole.Member), (added.Name, added.Role));
        var member = await app.SignedInClientAsync(email);
        Assert.Equal([board], await member.ListBoardsAsync());
        Assert.Equal(
            [("Olga Owner", BoardRole.Owner), ("Mia Member", BoardRole.Member)],
            (await member.GetBoardAsync(board.Id)).Members.Select(m => (m.Name, m.Role)));
    }

    [Theory]
    [InlineData("nobody@example.test", "No User has that email address.")]
    [InlineData("a\0b@example.test", "No User has that email address.")]
    [InlineData("", "Enter an email address.")]
    [InlineData("   ", "Enter an email address.")]
    [InlineData(null, "Enter an email address.")]
    public async Task An_email_that_is_no_Users_is_refused_with_a_message(string? email, string message)
    {
        var (owner, boardId) = await OwnerWithBoardAsync();

        var response = await owner.PostMemberAsync(boardId, email);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, await response.DetailAsync());
        Assert.Single((await owner.GetBoardAsync(boardId)).Members);
    }

    [Fact]
    public async Task Adding_someone_who_is_already_a_Member_is_refused_and_changes_nothing()
    {
        var (owner, boardId) = await OwnerWithBoardAsync();
        var email = await app.CreateUserAsync("Mia Member");
        await owner.AddMemberAsync(boardId, email);

        var response = await owner.PostMemberAsync(boardId, email);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Mia Member is already a Member of this Board.", await response.DetailAsync());
        Assert.Equal(2, (await owner.GetBoardAsync(boardId)).Members.Count);
    }

    [Fact]
    public async Task The_Owner_cannot_be_replaced_by_adding_them_again()
    {
        var email = await app.CreateUserAsync("Olga Owner");
        var owner = await app.SignedInClientAsync(email);
        var board = await owner.CreateBoardAsync();

        var response = await owner.PostMemberAsync(board.Id, email);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(BoardRole.Owner, Assert.Single((await owner.GetBoardAsync(board.Id)).Members).Role);
    }

    [Fact]
    public async Task Adding_the_same_User_several_times_at_once_adds_them_once()
    {
        var (owner, boardId) = await OwnerWithBoardAsync();
        var email = await app.CreateUserAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => owner.PostMemberAsync(boardId, email)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(2, (await owner.GetBoardAsync(boardId)).Members.Count);
    }

    [Fact]
    public async Task A_removed_Member_loses_access_on_their_next_request()
    {
        var (owner, boardId) = await OwnerWithBoardAsync();
        var email = await app.CreateUserAsync("Mia Member");
        var added = await owner.AddMemberAsync(boardId, email);
        var member = await app.SignedInClientAsync(email);
        await member.GetBoardAsync(boardId);

        var response = await owner.DeleteMemberAsync(boardId, added.UserId);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await member.GetAsync($"/api/boards/{boardId}", Ct)).StatusCode);
        Assert.Empty(await member.ListBoardsAsync());
        Assert.Equal("Olga Owner", Assert.Single((await owner.GetBoardAsync(boardId)).Members).Name);
    }

    [Fact]
    public async Task The_Owner_cannot_be_removed()
    {
        var (owner, boardId) = await OwnerWithBoardAsync();
        var ownerId = Assert.Single((await owner.GetBoardAsync(boardId)).Members).UserId;

        var response = await owner.DeleteMemberAsync(boardId, ownerId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The Owner can't be removed.", await response.DetailAsync());
        Assert.Equal(BoardRole.Owner, Assert.Single((await owner.GetBoardAsync(boardId)).Members).Role);
    }

    [Fact]
    public async Task Removing_someone_who_is_not_a_Member_of_this_Board_is_not_found()
    {
        var (owner, boardId) = await OwnerWithBoardAsync();
        var (other, otherBoardId) = await OwnerWithBoardAsync();
        var elsewhere = await other.AddMemberAsync(otherBoardId, await app.CreateUserAsync());

        var response = await owner.DeleteMemberAsync(boardId, elsewhere.UserId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(2, (await other.GetBoardAsync(otherBoardId)).Members.Count);
    }

    [Fact]
    public async Task Removing_the_same_Member_several_times_at_once_removes_them_once()
    {
        var (owner, boardId) = await OwnerWithBoardAsync();
        var added = await owner.AddMemberAsync(boardId, await app.CreateUserAsync());

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => owner.DeleteMemberAsync(boardId, added.UserId)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(7, responses.Count(response => response.StatusCode == HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task A_Member_who_is_not_the_Owner_is_told_Owner_only_and_nothing_changes()
    {
        var (owner, boardId) = await OwnerWithBoardAsync();
        var ownerId = Assert.Single((await owner.GetBoardAsync(boardId)).Members).UserId;
        var email = await app.CreateUserAsync();
        var self = await owner.AddMemberAsync(boardId, email);
        var other = await owner.AddMemberAsync(boardId, await app.CreateUserAsync());
        var member = await app.SignedInClientAsync(email);
        var outsider = await app.CreateUserAsync();

        foreach (var refused in new[]
                 {
                     await member.PostMemberAsync(boardId, outsider),
                     await member.PostMemberAsync(boardId, "nobody@example.test"),
                     await member.DeleteMemberAsync(boardId, other.UserId),
                     await member.DeleteMemberAsync(boardId, ownerId),
                     await member.DeleteMemberAsync(boardId, self.UserId),
                     await member.DeleteBoardAsync(boardId),
                 })
        {
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
            Assert.Equal("Only the Owner of the Board can do that.", await refused.DetailAsync());
        }

        Assert.Equal(3, (await owner.GetBoardAsync(boardId)).Members.Count);
    }

    [Fact]
    public async Task Someone_who_is_not_a_Member_gets_not_found_and_nothing_changes()
    {
        var (owner, boardId) = await OwnerWithBoardAsync();
        var added = await owner.AddMemberAsync(boardId, await app.CreateUserAsync());
        var email = await app.CreateUserAsync();
        var outsider = await app.SignedInClientAsync(email);

        foreach (var refused in new[]
                 {
                     await outsider.PostMemberAsync(boardId, email),
                     await outsider.DeleteMemberAsync(boardId, added.UserId),
                     await outsider.DeleteBoardAsync(boardId),
                 })
        {
            Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        }

        Assert.Equal(2, (await owner.GetBoardAsync(boardId)).Members.Count);
    }

    /// <summary>A new Owner, signed in, with a Board that has no other Member.</summary>
    private async Task<(HttpClient Owner, Guid BoardId)> OwnerWithBoardAsync()
    {
        var owner = await app.SignedInClientAsync(await app.CreateUserAsync("Olga Owner"));
        return (owner, (await owner.CreateBoardAsync()).Id);
    }
}

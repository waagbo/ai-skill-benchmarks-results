using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class MemberTests(AppFixture app)
{
    private static Task<HttpResponseMessage> AddAsync(TestBoard board, string email) =>
        board.Owner.SendAsync(HttpMethod.Post, $"{board.Url}/members", new AddMemberRequest(email));

    private async Task<(Browser Browser, string Email, Guid Id)> UserAsync(string name)
    {
        var email = await app.Server.NewUserAsync(name);
        var browser = await app.Server.SignedInAsync(email);
        return (browser, email, (await browser.GetAsync<UserDto>("api/auth/me")).Id);
    }

    [Fact]
    public async Task The_owner_adds_a_user_by_email_in_any_letter_case()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var (member, email, _) = await UserAsync("Mia Member");
        using var __ = member;

        var response = await AddAsync(board, $"  {email.ToUpperInvariant()} ");

        response.EnsureSuccessStatusCode();
        var seen = await member.GetAsync<BoardDto>(board.Url);
        Assert.False(seen.IsOwner);
        Assert.Equal([("Olga Owner", true), ("Mia Member", false)], seen.Members.Select(m => (m.Name, m.IsOwner)));
        Assert.Contains(await member.GetAsync<List<BoardSummaryDto>>("api/boards"), b => b.Id == board.Id);
    }

    [Fact]
    public async Task An_unknown_address_and_a_user_already_on_the_board_are_said_so()
    {
        using var board = await TestBoard.CreateAsync(app.Server);
        var (member, email, _) = await UserAsync("Mia Member");
        member.Dispose();
        (await AddAsync(board, email)).EnsureSuccessStatusCode();
        var owner = (await board.Owner.GetAsync<UserDto>("api/auth/me")).Email;

        var unknown = await AddAsync(board, "nobody@example.test");
        var again = await AddAsync(board, email);
        var self = await AddAsync(board, owner);

        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.UnknownUser), await unknown.RefusalAsync());
        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.AlreadyMember), await again.RefusalAsync());
        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.AlreadyMember), await self.RefusalAsync());
        Assert.Equal(2, (await board.ReadAsync()).Members.Count);
    }

    [Fact]
    public async Task An_address_that_the_database_cannot_hold_is_an_unknown_one()
    {
        using var board = await TestBoard.CreateAsync(app.Server);

        var response = await AddAsync(board, "alice\0@example.test");

        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.UnknownUser), await response.RefusalAsync());
    }

    [Fact]
    public async Task Members_do_everything_but_manage_members_and_delete_the_board()
    {
        using var board = await TestBoard.CreateAsync(app.Server);
        var (member, email, id) = await UserAsync("Mia Member");
        using var _ = member;
        (await AddAsync(board, email)).EnsureSuccessStatusCode();
        var owner = (await board.ReadAsync()).Members[0].Id;

        var list = await member.SendAsync(HttpMethod.Post, $"{board.Url}/lists", new ListNameRequest("Theirs"));
        var add = await member.SendAsync(HttpMethod.Post, $"{board.Url}/members", new AddMemberRequest(email));
        var remove = await member.SendAsync(HttpMethod.Delete, $"{board.Url}/members/{owner}");
        var delete = await member.SendAsync(HttpMethod.Delete, board.Url);

        Assert.Equal(HttpStatusCode.Created, list.StatusCode);
        Assert.Equal((HttpStatusCode.Forbidden, ErrorCodes.OwnerOnly), await add.RefusalAsync());
        Assert.Equal((HttpStatusCode.Forbidden, ErrorCodes.OwnerOnly), await remove.RefusalAsync());
        Assert.Equal((HttpStatusCode.Forbidden, ErrorCodes.OwnerOnly), await delete.RefusalAsync());
        Assert.Equal(2, (await board.ReadAsync()).Members.Count);
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        using var board = await TestBoard.CreateAsync(app.Server);
        var owner = (await board.ReadAsync()).Members[0].Id;

        var response = await board.Owner.SendAsync(HttpMethod.Delete, $"{board.Url}/members/{owner}");

        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await response.RefusalAsync());
        Assert.Single((await board.ReadAsync()).Members);
    }

    [Fact]
    public async Task A_removed_member_is_shut_out_and_their_assignments_come_back_with_them()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var (member, email, id) = await UserAsync("Mia Member");
        using var _ = member;
        (await AddAsync(board, email)).EnsureSuccessStatusCode();
        var card = await board.AddCardAsync("To do", "Card");
        await board.SaveAsync(card, (await board.OpenAsync(card)).Unchanged() with { AssigneeIds = [id] });
        Assert.Equal([id], (await board.CardAsync("Card")).AssigneeIds);
        var openedWithThem = await board.OpenAsync(card);

        (await board.Owner.SendAsync(HttpMethod.Delete, $"{board.Url}/members/{id}")).EnsureSuccessStatusCode();

        var next = await member.SendAsync(HttpMethod.Get, board.Url);
        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.BoardNotFound), await next.RefusalAsync());
        Assert.Empty((await board.CardAsync("Card")).AssigneeIds);
        Assert.Empty((await board.OpenAsync(card)).AssigneeIds);

        // A dialog that was open meanwhile still saves, and so does one opened since: neither drops the assignment.
        (await board.SaveAsync(card, openedWithThem.Unchanged() with { Title = "Card" })).EnsureSuccessStatusCode();
        (await board.SaveAsync(card, (await board.OpenAsync(card)).Unchanged())).EnsureSuccessStatusCode();
        (await AddAsync(board, email)).EnsureSuccessStatusCode();
        Assert.Equal([id], (await board.CardAsync("Card")).AssigneeIds);
    }

    [Fact]
    public async Task A_dialog_opened_while_a_member_was_away_cannot_save_over_their_return()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var (member, email, id) = await UserAsync("Mia Member");
        member.Dispose();
        (await AddAsync(board, email)).EnsureSuccessStatusCode();
        var card = await board.AddCardAsync("To do", "Card");
        await board.SaveAsync(card, (await board.OpenAsync(card)).Unchanged() with { AssigneeIds = [id] });
        (await board.Owner.SendAsync(HttpMethod.Delete, $"{board.Url}/members/{id}")).EnsureSuccessStatusCode();
        var openedWithoutThem = await board.OpenAsync(card);
        (await AddAsync(board, email)).EnsureSuccessStatusCode();

        var response = await board.SaveAsync(card, openedWithoutThem.Unchanged() with { Title = "Renamed" });

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.CardChanged), await response.RefusalAsync());
        Assert.Equal([id], (await board.CardAsync("Card")).AssigneeIds);
    }

    [Fact]
    public async Task Only_someone_on_the_board_can_be_assigned()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var (stranger, _, id) = await UserAsync("Sam Stranger");
        stranger.Dispose();
        var card = await board.AddCardAsync("To do", "Card");

        var response = await board.SaveAsync(
            card, (await board.OpenAsync(card)).Unchanged() with { AssigneeIds = [id] });

        Assert.Equal((HttpStatusCode.Conflict, ErrorCodes.NotAMember), await response.RefusalAsync());
        Assert.Empty((await board.CardAsync("Card")).AssigneeIds);
    }
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

public sealed class AssigneeTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Member_assigns_Members_to_a_Card_and_unassigns_them_and_each_change_raises_its_version()
    {
        var (owner, member, browser, board, card) = await NewCardAsync();
        Assert.Empty(card.AssigneeIds);

        var one = await SaveAssigneesAsync(browser, board, card, member.Id);
        var both = await SaveAssigneesAsync(browser, board, one, member.Id, owner.Id);
        var other = await SaveAssigneesAsync(browser, board, both, owner.Id);
        var none = await SaveAssigneesAsync(browser, board, other);

        Assert.Equal([member.Id], one.AssigneeIds);
        Assert.Equal(new[] { member.Id, owner.Id }.Order(), both.AssigneeIds.Order());
        Assert.Equal([owner.Id], other.AssigneeIds);
        Assert.Empty(none.AssigneeIds);
        int[] versions = [card.Version, one.Version, both.Version, other.Version, none.Version];
        Assert.Equal(versions.Distinct().Order(), versions);
    }

    [Fact]
    public async Task The_open_Board_has_each_Cards_Assignees_and_saving_the_same_ones_again_leaves_the_version()
    {
        var (owner, member, browser, board, card) = await NewCardAsync();
        var saved = await SaveAssigneesAsync(browser, board, card, member.Id, owner.Id);

        var again = await SaveAssigneesAsync(browser, board, saved, owner.Id, member.Id, owner.Id);

        Assert.Equal(saved.Version, again.Version);
        var onBoard = Assert.Single(await browser.GetCardsAsync(board, card.ListId));
        Assert.Equal(new[] { member.Id, owner.Id }.Order(), onBoard.AssigneeIds.Order());
    }

    [Theory]
    [InlineData("a User who is not on the Board")]
    [InlineData("the Owner of another Board")]
    [InlineData("nobody at all")]
    [InlineData("a Viewer of the Board")]
    public async Task Only_the_Owner_and_Editors_can_be_assigned_and_nothing_of_a_refused_save_is_applied(string who)
    {
        var (_, member, browser, board, card) = await NewCardAsync();
        var (stranger, strangerBrowser) = await app.SignInNewUserAsync();
        if (who == "the Owner of another Board")
            await strangerBrowser.CreateBoardAsync();
        if (who == "a Viewer of the Board")
            await app.AddMemberAsync(board, stranger, BoardRole.Viewer);
        var id = who == "nobody at all" ? Guid.NewGuid() : stranger.Id;

        var response = await browser.SaveCardAsync(
            board, card.Id, SaveCardRequest.From(card) with { Title = "Changed", AssigneeIds = [member.Id, id] });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            "Only the Owner and Editors of this board can be assigned.",
            (await response.Content.ReadFromJsonAsync<ProblemDetails>(cancel))!.Detail);
        var after = await browser.GetCardAsync(board, card.Id);
        Assert.Equal((card.Title, card.Version), (after.Title, after.Version));
        Assert.Empty(after.AssigneeIds);
    }

    private const string Removes = "removes them";
    private const string MakesViewer = "makes them a Viewer";

    [Theory]
    [InlineData(Removes)]
    [InlineData(MakesViewer)]
    public async Task The_Owner_unassigns_a_Member_from_every_Card_of_the_Board_and_raises_those_versions(string how)
    {
        var (owner, member, ownerBrowser, board, card) = await NewCardAsync();
        var shared = await SaveAssigneesAsync(ownerBrowser, board, card, member.Id, owner.Id);
        var theirs = await SaveAssigneesAsync(
            ownerBrowser, board, await ownerBrowser.AddCardAsync(board, card.ListId), member.Id);
        var others = await SaveAssigneesAsync(
            ownerBrowser, board, await ownerBrowser.AddCardAsync(board, card.ListId), owner.Id);
        // The same User is also on another Board, which the removal leaves alone.
        var otherBoard = (await ownerBrowser.CreateBoardAsync()).Id;
        await app.AddMemberAsync(otherBoard, member);
        var otherList = await ownerBrowser.AddListAsync(otherBoard);
        var elsewhere = await SaveAssigneesAsync(
            ownerBrowser, otherBoard, await ownerBrowser.AddCardAsync(otherBoard, otherList.Id), member.Id);

        await TakeOffCardsAsync(how, ownerBrowser, board, member.Id);

        var sharedAfter = await ownerBrowser.GetCardAsync(board, shared.Id);
        var theirsAfter = await ownerBrowser.GetCardAsync(board, theirs.Id);
        Assert.Equal([owner.Id], sharedAfter.AssigneeIds);
        Assert.Empty(theirsAfter.AssigneeIds);
        Assert.True(sharedAfter.Version > shared.Version);
        Assert.True(theirsAfter.Version > theirs.Version);
        Assert.Equal(others, await ownerBrowser.GetCardAsync(board, others.Id));
        Assert.Equal(elsewhere, await ownerBrowser.GetCardAsync(otherBoard, elsewhere.Id));
        // A dialog that opened before the removal cannot put them back.
        var stale = await ownerBrowser.SaveCardAsync(board, shared.Id, SaveCardRequest.From(shared));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
    }

    [Theory]
    [InlineData(Removes)]
    [InlineData(MakesViewer)]
    public async Task Unassigning_a_Member_reaches_Archived_cards_and_raises_their_versions(string how)
    {
        var (_, member, ownerBrowser, board, card) = await NewCardAsync();
        var assigned = await SaveAssigneesAsync(ownerBrowser, board, card, member.Id);
        var unassigned = await SaveAssigneesAsync(
            ownerBrowser, board, await ownerBrowser.AddCardAsync(board, card.ListId));
        (await ownerBrowser.ArchiveCardAsync(board, assigned)).EnsureSuccessStatusCode();
        (await ownerBrowser.ArchiveCardAsync(board, unassigned)).EnsureSuccessStatusCode();

        await TakeOffCardsAsync(how, ownerBrowser, board, member.Id);

        (await ownerBrowser.RestoreCardAsync(board, assigned.Id)).EnsureSuccessStatusCode();
        (await ownerBrowser.RestoreCardAsync(board, unassigned.Id)).EnsureSuccessStatusCode();
        var restored = await ownerBrowser.GetCardAsync(board, assigned.Id);
        var untouched = await ownerBrowser.GetCardAsync(board, unassigned.Id);
        Assert.Empty(restored.AssigneeIds);
        // Both were archived and restored; only the one they were on has a change more.
        Assert.Equal(
            untouched.Version - unassigned.Version + 1,
            restored.Version - assigned.Version);
    }

    [Fact]
    public async Task Adding_the_same_User_again_does_not_bring_the_assignments_back()
    {
        var (_, member, ownerBrowser, board, card) = await NewCardAsync();
        await SaveAssigneesAsync(ownerBrowser, board, card, member.Id);
        await RemoveMemberAsync(ownerBrowser, board, member.Id);

        (await ownerBrowser.PostAsJsonAsync(
            $"/api/boards/{board}/members", new AddMemberRequest(member.Email, BoardRole.Editor), cancel))
            .EnsureSuccessStatusCode();

        Assert.Empty((await ownerBrowser.GetCardAsync(board, card.Id)).AssigneeIds);
    }

    [Fact]
    public async Task Making_a_Viewer_an_Editor_again_does_not_bring_the_assignments_back()
    {
        var (_, member, ownerBrowser, board, card) = await NewCardAsync();
        await SaveAssigneesAsync(ownerBrowser, board, card, member.Id);
        await ChangeRoleAsync(ownerBrowser, board, member.Id, BoardRole.Viewer);
        var without = await ownerBrowser.GetCardAsync(board, card.Id);

        await ChangeRoleAsync(ownerBrowser, board, member.Id, BoardRole.Editor);

        Assert.Equal(without, await ownerBrowser.GetCardAsync(board, card.Id));
        Assert.Empty(without.AssigneeIds);
    }

    [Theory]
    [InlineData(Removes)]
    [InlineData(MakesViewer)]
    public async Task A_Member_taken_off_while_saves_are_assigning_them_ends_up_on_no_Card(string how)
    {
        var (_, member, browser, board, card) = await NewCardAsync();

        for (var round = 0; round < 5; round++)
        {
            if (round > 0 && how == Removes)
                await app.AddMemberAsync(board, member);
            else if (round > 0)
                await ChangeRoleAsync(browser, board, member.Id, BoardRole.Editor);
            var cards = new List<CardDto>();
            for (var i = 0; i < 8; i++)
                cards.Add(await browser.AddCardAsync(board, card.ListId));

            var saving = cards.Select(c => browser.SaveCardAsync(
                board, c.Id, SaveCardRequest.From(c) with { AssigneeIds = [member.Id] })).ToList();
            await TakeOffCardsAsync(how, browser, board, member.Id);
            var responses = await Task.WhenAll(saving);

            // Each save either came first and was undone by the Owner's change, or was refused.
            Assert.All(responses, r => Assert.Contains(
                r.StatusCode, new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict }));
            Assert.All(
                await browser.GetCardsAsync(board, card.ListId), c => Assert.Empty(c.AssigneeIds));
        }
    }

    private async Task RemoveMemberAsync(HttpClient owner, Guid board, Guid userId)
    {
        var response = await owner.DeleteAsync($"/api/boards/{board}/members/{userId}", cancel);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private Task TakeOffCardsAsync(string how, HttpClient owner, Guid board, Guid userId) =>
        how == Removes
            ? RemoveMemberAsync(owner, board, userId)
            : ChangeRoleAsync(owner, board, userId, BoardRole.Viewer);

    private async Task ChangeRoleAsync(HttpClient owner, Guid board, Guid userId, BoardRole role)
    {
        var response = await owner.PutAsJsonAsync(
            $"/api/boards/{board}/members/{userId}", new ChangeRoleRequest(role), cancel);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    /// <summary>A Board with an Owner and one other Member, and a Card on it. The browser is the Owner's.</summary>
    private async Task<(UserDto Owner, UserDto Member, HttpClient Browser, Guid Board, CardDto Card)> NewCardAsync()
    {
        var (owner, browser) = await app.SignInNewUserAsync("Olga Owner");
        var member = await app.CreateUserAsync("Mira Member");
        var board = (await browser.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, member);
        var list = await browser.AddListAsync(board);
        return (owner, member, browser, board, await browser.AddCardAsync(board, list.Id));
    }

    /// <summary>Saves the card dialog with these Assignees on the Card, and reads the Card again.</summary>
    private static async Task<CardDto> SaveAssigneesAsync(
        HttpClient browser, Guid board, CardDto card, params Guid[] userIds)
    {
        var response = await browser.SaveCardAsync(
            board, card.Id, SaveCardRequest.From(card) with { AssigneeIds = userIds });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return await browser.GetCardAsync(board, card.Id);
    }
}

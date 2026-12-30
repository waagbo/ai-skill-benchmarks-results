using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

public sealed class RoleTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(BoardRole.Editor)]
    [InlineData(BoardRole.Viewer)]
    public async Task The_Owner_adds_a_Member_with_a_role_that_every_Member_sees(BoardRole role)
    {
        var (_, owner) = await app.SignInNewUserAsync("Olga Owner");
        var (member, browser) = await app.SignInNewUserAsync("Mira Member");
        var board = (await owner.CreateBoardAsync()).Id;

        var response = await owner.PostAsJsonAsync(
            $"/api/boards/{board}/members", new AddMemberRequest(member.Email, role), cancel);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var seen = await BoardAsync(browser, board);
        Assert.Equal(role, seen.Role);
        Assert.Equal(
            [("Mira Member", role), ("Olga Owner", BoardRole.Owner)], seen.Members.Select(m => (m.Name, m.Role)));
    }

    [Fact]
    public async Task A_role_change_applies_to_the_Members_very_next_request()
    {
        var (_, owner, member, browser, board) = await BoardWithMemberAsync();

        var toViewer = await ChangeRoleAsync(owner, board, member.Id, BoardRole.Viewer);
        var asViewer = await browser.PostAsJsonAsync($"/api/boards/{board}/lists", new AddListRequest("No"), cancel);
        var toEditor = await ChangeRoleAsync(owner, board, member.Id, BoardRole.Editor);
        var asEditor = await browser.PostAsJsonAsync($"/api/boards/{board}/lists", new AddListRequest("Yes"), cancel);

        Assert.Equal(HttpStatusCode.NoContent, toViewer.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, asViewer.StatusCode);
        Assert.Equal(
            "You are a Viewer of this board, so you cannot change it.", await DetailAsync(asViewer));
        Assert.Equal(HttpStatusCode.NoContent, toEditor.StatusCode);
        Assert.True(asEditor.IsSuccessStatusCode);
        Assert.Equal(["Yes"], (await browser.GetListsAsync(board)).Select(l => l.Name));
    }

    /// <summary>
    /// Takes the server's own route list and request types, so that it also covers endpoints added later.
    /// </summary>
    [Fact]
    public async Task Every_request_that_changes_something_on_a_Board_is_refused_to_a_Viewer()
    {
        var (_, owner, member, browser, board) = await BoardWithMemberAsync(BoardRole.Viewer);
        var requests = ChangesOnABoard(board, member.Id);
        var notRefused = new List<string>();
        foreach (var change in requests)
        {
            var response = await change.SendAsync(browser, cancel);
            if (response.StatusCode != HttpStatusCode.Forbidden)
                notRefused.Add($"{change.Method} {change.Path}: {(int)response.StatusCode}");
        }

        Assert.Contains(requests, r => (r.Method, r.Path) == ("DELETE", $"/api/boards/{board}"));
        Assert.Contains(requests, r => (r.Method, r.Path) == ("POST", $"/api/boards/{board}/members"));
        Assert.Empty(notRefused);
        Assert.Equal(2, (await BoardAsync(owner, board)).Members.Count);
    }

    /// <summary>The same for a request that was let in while its sender could still change the Board.</summary>
    [Fact]
    public async Task Every_change_already_on_its_way_from_a_Member_made_a_Viewer_is_refused()
    {
        var (_, owner, member, browser, board) = await BoardWithMemberAsync();
        var changes = ChangesOnABoard(board, member.Id);

        var responses = await app.SendWhileBusyAsync(
            board,
            db => db.Memberships.Where(m => m.BoardId == board && m.UserId == member.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(m => m.Role, BoardRole.Viewer), cancel),
            changes.Select(change => (Func<Task<HttpResponseMessage>>)(() => change.SendAsync(browser, cancel))));

        Assert.Empty(changes.Zip(responses)
            .Where(sent => sent.Second.StatusCode != HttpStatusCode.Forbidden)
            .Select(sent => $"{sent.First.Method} {sent.First.Path}: {(int)sent.Second.StatusCode}"));
        Assert.Equal(2, (await BoardAsync(owner, board)).Members.Count);
    }

    [Theory]
    [InlineData(true, HttpStatusCode.NotFound)]
    [InlineData(false, HttpStatusCode.Forbidden)]
    public async Task A_Comment_on_its_way_from_a_Member_who_may_no_longer_add_it_is_not_added(
        bool removed, HttpStatusCode refusal)
    {
        var (_, owner, member, browser, board) = await BoardWithMemberAsync();
        var card = await owner.AddCardAsync(board, (await owner.AddListAsync(board)).Id);

        var responses = await app.SendWhileBusyAsync(
            board,
            db =>
            {
                var membership = db.Memberships.Where(m => m.BoardId == board && m.UserId == member.Id);
                return removed
                    ? membership.ExecuteDeleteAsync(cancel)
                    : membership.ExecuteUpdateAsync(set => set.SetProperty(m => m.Role, BoardRole.Viewer), cancel);
            },
            () => browser.AddCommentAsync(board, card.Id, "Too late"));

        Assert.Equal(refusal, Assert.Single(responses).StatusCode);
        Assert.Empty(await owner.GetCommentsAsync(board, card.Id));
    }

    [Fact]
    public async Task A_Viewer_reads_the_Board_its_Cards_and_its_Archived_cards()
    {
        var (_, owner, member, browser, board) = await BoardWithMemberAsync(BoardRole.Viewer);
        var list = await owner.AddListAsync(board);
        var card = await owner.AddCardAsync(board, list.Id, "Kept");
        var archived = await owner.AddCardAsync(board, list.Id, "Set aside");
        (await owner.ArchiveCardAsync(board, archived)).EnsureSuccessStatusCode();

        Assert.Equal(["Kept"], (await BoardAsync(browser, board)).Cards.Select(c => c.Title));
        Assert.Equal("Kept", (await browser.GetCardAsync(board, card.Id)).Title);
        Assert.Equal(["Set aside"], (await browser.GetArchivedCardsAsync(board)).Select(c => c.Title));
    }

    [Theory]
    [InlineData(BoardRole.Owner)]
    [InlineData((BoardRole)99)]
    public async Task Nobody_can_be_made_Owner_or_given_a_role_there_is_not(BoardRole role)
    {
        var (_, owner, member, _, board) = await BoardWithMemberAsync();
        var other = await app.CreateUserAsync();

        var add = await owner.PostAsJsonAsync(
            $"/api/boards/{board}/members", new AddMemberRequest(other.Email, role), cancel);
        var change = await ChangeRoleAsync(owner, board, member.Id, role);

        Assert.Equal(HttpStatusCode.BadRequest, add.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, change.StatusCode);
        var members = (await BoardAsync(owner, board)).Members;
        Assert.Equal([BoardRole.Editor, BoardRole.Owner], members.Select(m => m.Role).Order());
    }

    [Fact]
    public async Task The_Owners_role_cannot_change()
    {
        var (owner, browser) = await app.SignInNewUserAsync();
        var board = (await browser.CreateBoardAsync()).Id;

        var response = await ChangeRoleAsync(browser, board, owner.Id, BoardRole.Viewer);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The Owner's role cannot change.", await DetailAsync(response));
        Assert.Equal(BoardRole.Owner, (await BoardAsync(browser, board)).Role);
    }

    [Fact]
    public async Task Only_the_Owner_may_change_a_role()
    {
        var (_, owner, _, editor, board) = await BoardWithMemberAsync();
        var other = await app.CreateUserAsync();
        await app.AddMemberAsync(board, other);
        var (_, stranger) = await app.SignInNewUserAsync();

        var byEditor = await ChangeRoleAsync(editor, board, other.Id, BoardRole.Viewer);
        var byStranger = await ChangeRoleAsync(stranger, board, other.Id, BoardRole.Viewer);

        Assert.Equal(HttpStatusCode.Forbidden, byEditor.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, byStranger.StatusCode);
        Assert.Equal(
            BoardRole.Editor, (await BoardAsync(owner, board)).Members.Single(m => m.UserId == other.Id).Role);
    }

    [Fact]
    public async Task Changing_the_role_of_a_User_who_is_not_a_Member_finds_nothing()
    {
        var (_, owner) = await app.SignInNewUserAsync();
        var stranger = await app.CreateUserAsync();
        var board = (await owner.CreateBoardAsync()).Id;

        var response = await ChangeRoleAsync(owner, board, stranger.Id, BoardRole.Editor);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Single((await BoardAsync(owner, board)).Members);
    }

    [Fact]
    public async Task Making_an_Editor_a_Viewer_unassigns_them_from_every_Card_Archived_cards_included()
    {
        var (ownerUser, owner, member, _, board) = await BoardWithMemberAsync();
        var list = await owner.AddListAsync(board);
        var shown = await AssignedCardAsync(owner, board, list.Id, member.Id, ownerUser.Id);
        var archived = await AssignedCardAsync(owner, board, list.Id, member.Id);
        var others = await AssignedCardAsync(owner, board, list.Id, ownerUser.Id);
        (await owner.ArchiveCardAsync(board, archived)).EnsureSuccessStatusCode();
        var elsewhere = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(elsewhere, member);
        var kept = await AssignedCardAsync(owner, elsewhere, (await owner.AddListAsync(elsewhere)).Id, member.Id);

        (await ChangeRoleAsync(owner, board, member.Id, BoardRole.Viewer)).EnsureSuccessStatusCode();

        var shownAfter = await owner.GetCardAsync(board, shown.Id);
        Assert.Equal([ownerUser.Id], shownAfter.AssigneeIds);
        Assert.True(shownAfter.Version > shown.Version);
        var othersAfter = await owner.GetCardAsync(board, others.Id);
        Assert.Equal((others.Version, ownerUser.Id), (othersAfter.Version, Assert.Single(othersAfter.AssigneeIds)));
        (await owner.RestoreCardAsync(board, archived.Id)).EnsureSuccessStatusCode();
        var archivedAfter = await owner.GetCardAsync(board, archived.Id);
        Assert.Empty(archivedAfter.AssigneeIds);
        // Archiving and restoring change the version of a Card by themselves; the unassigning is one change more.
        var othersRoundTrip = await ArchiveAndRestoreAsync(owner, board, othersAfter);
        Assert.Equal(
            othersRoundTrip.Version - othersAfter.Version + 1, archivedAfter.Version - archived.Version);
        Assert.Equal([member.Id], (await owner.GetCardAsync(elsewhere, kept.Id)).AssigneeIds);
    }

    [Fact]
    public async Task A_save_that_would_newly_assign_a_Viewer_is_refused_and_applies_nothing()
    {
        var (_, owner, member, _, board) = await BoardWithMemberAsync(BoardRole.Viewer);
        var card = await owner.AddCardAsync(board, (await owner.AddListAsync(board)).Id);

        var response = await owner.SaveCardAsync(
            board, card.Id, SaveCardRequest.From(card) with { Title = "Changed", AssigneeIds = [member.Id] });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("A Viewer cannot be assigned to a card.", await DetailAsync(response));
        var after = await owner.GetCardAsync(board, card.Id);
        Assert.Equal((card.Title, card.Version), (after.Title, after.Version));
        Assert.Empty(after.AssigneeIds);
    }

    [Fact]
    public async Task A_Member_made_a_Viewer_while_saves_are_assigning_them_ends_up_on_no_Card()
    {
        var (_, owner, member, _, board) = await BoardWithMemberAsync();
        var list = await owner.AddListAsync(board);

        for (var round = 0; round < 5; round++)
        {
            if (round > 0)
                (await ChangeRoleAsync(owner, board, member.Id, BoardRole.Editor)).EnsureSuccessStatusCode();
            var cards = new List<CardDto>();
            for (var i = 0; i < 8; i++)
                cards.Add(await owner.AddCardAsync(board, list.Id));

            var saving = cards.Select(c => owner.SaveCardAsync(
                board, c.Id, SaveCardRequest.From(c) with { AssigneeIds = [member.Id] })).ToList();
            (await ChangeRoleAsync(owner, board, member.Id, BoardRole.Viewer)).EnsureSuccessStatusCode();
            var responses = await Task.WhenAll(saving);

            // Each save either came first and was undone by the change of role, or was refused.
            Assert.All(responses, r => Assert.Contains(
                r.StatusCode, new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict }));
            Assert.All(await owner.GetCardsAsync(board, list.Id), c => Assert.Empty(c.AssigneeIds));
        }
    }

    private sealed record Change(string Method, string Path, Type? Body)
    {
        public Task<HttpResponseMessage> SendAsync(HttpClient browser, CancellationToken cancel) =>
            browser.SendAsync(
                new HttpRequestMessage(new HttpMethod(Method), Path)
                {
                    // A body that cannot be read is refused as a bad request before anybody's role is looked at.
                    Content = Body is null ? null : JsonContent.Create(Sample(Body)),
                },
                cancel);
    }

    /// <summary>Every request on the Board that is not a read, from the server's own route list.</summary>
    private List<Change> ChangesOnABoard(Guid board, Guid userId) =>
        [.. app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api/boards/{boardId"))
            .SelectMany(endpoint => endpoint.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods
                .Where(method => method != "GET")
                .Select(method => new Change(
                    method,
                    FillIn(endpoint.RoutePattern.RawText!, board, userId),
                    endpoint.Metadata.GetMetadata<IAcceptsMetadata>()?.RequestType)))];

    /// <summary>A well-formed value of the type, as the server reads it from JSON.</summary>
    private static JsonNode? Sample(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is not null)
            return null;
        if (type == typeof(string))
            return "";
        if (type == typeof(bool))
            return false;
        if (type == typeof(Guid))
            return Guid.Empty.ToString();
        if (type.IsEnum || type.IsPrimitive)
            return 0;
        if (type.IsAssignableTo(typeof(System.Collections.IEnumerable)))
            return new JsonArray();

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        };
        return new JsonObject(options.GetTypeInfo(type).Properties
            .Select(p => KeyValuePair.Create(p.Name, Sample(p.PropertyType))));
    }

    private static string FillIn(string route, Guid board, Guid member) =>
        System.Text.RegularExpressions.Regex.Replace(
            route.Replace("{boardId:guid}", board.ToString()).Replace("{userId:guid}", member.ToString()),
            @"\{[^}]+\}", _ => Guid.NewGuid().ToString()).TrimEnd('/');

    /// <summary>A Board with an Owner and one other Member, and a browser for each.</summary>
    private async Task<(UserDto OwnerUser, HttpClient Owner, UserDto Member, HttpClient Browser, Guid Board)>
        BoardWithMemberAsync(BoardRole role = BoardRole.Editor)
    {
        var (ownerUser, owner) = await app.SignInNewUserAsync("Olga Owner");
        var (member, browser) = await app.SignInNewUserAsync("Mira Member");
        var board = (await owner.CreateBoardAsync()).Id;
        await app.AddMemberAsync(board, member, role);
        return (ownerUser, owner, member, browser, board);
    }

    private static async Task<CardDto> AssignedCardAsync(
        HttpClient browser, Guid board, Guid list, params Guid[] userIds)
    {
        var card = await browser.AddCardAsync(board, list);
        (await browser.SaveCardAsync(board, card.Id, SaveCardRequest.From(card) with { AssigneeIds = [.. userIds] }))
            .EnsureSuccessStatusCode();
        return await browser.GetCardAsync(board, card.Id);
    }

    private static async Task<CardDto> ArchiveAndRestoreAsync(HttpClient browser, Guid board, CardDto card)
    {
        (await browser.ArchiveCardAsync(board, card)).EnsureSuccessStatusCode();
        (await browser.RestoreCardAsync(board, card.Id)).EnsureSuccessStatusCode();
        return await browser.GetCardAsync(board, card.Id);
    }

    private Task<HttpResponseMessage> ChangeRoleAsync(HttpClient browser, Guid board, Guid userId, BoardRole role) =>
        browser.PutAsJsonAsync($"/api/boards/{board}/members/{userId}", new ChangeRoleRequest(role), cancel);

    private async Task<BoardDto> BoardAsync(HttpClient browser, Guid board) =>
        (await browser.GetFromJsonAsync<BoardDto>($"/api/boards/{board}", cancel))!;

    private async Task<string?> DetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>(cancel))!.Detail;
}

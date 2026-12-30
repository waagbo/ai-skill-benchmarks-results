using System.Net;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class RoleTests(AppFixture app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static Task<HttpResponseMessage> SetRoleAsync(Browser who, TestBoard board, Guid member, BoardRole? role) =>
        who.SendAsync(HttpMethod.Put, $"{board.Url}/members/{member}/role", new SetRoleRequest(role));

    [Fact]
    public async Task Every_change_by_a_viewer_is_refused()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do", "Empty");
        var card = await board.AddCardAsync("To do", "Untouched");
        var comment = await (await board.Owner.SendAsync(
            HttpMethod.Post, $"{board.Url}/cards/{card}/comments", new CreateCommentRequest("Stays"))).IdAsync();
        var label = await (await board.Owner.SendAsync(
            HttpMethod.Post, $"{board.Url}/labels", new CreateLabelRequest("Kept", LabelColor.Teal))).IdAsync();
        using var viewer = await board.AddMemberAsync(app.Server, "Vera Viewer", BoardRole.Viewer);
        var before = await board.ReadAsync();
        var ids = new Dictionary<string, Guid>
        {
            ["{boardId:guid}"] = board.Id,
            ["{listId:guid}"] = before.Lists[1].Id,
            ["{cardId:guid}"] = card,
            ["{commentId:guid}"] = comment,
            ["{labelId:guid}"] = label,
            ["{memberId:guid}"] = viewer.Id,
        };
        var changes =
            (from endpoint in app.Server.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
             let route = endpoint.RoutePattern.RawText!.Trim('/')
             where route.StartsWith("api/boards/{boardId")
             from method in endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"]
             where method != "GET"
             select (Method: new HttpMethod(method), Route: route)).ToList();
        Assert.True(changes.Count >= 17, "The list of changes looks incomplete.");

        foreach (var (method, route) in changes)
        {
            var url = string.Join('/', route.Split('/').Select(part => ids.TryGetValue(part, out var id) ? $"{id}" : part));
            var response = await viewer.Browser.SendAsync(method, url, new { name = "New", title = "New", text = "New" });

            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{method} {route}: {response.StatusCode}");
        }

        var after = await board.ReadAsync();
        Assert.Equal(before.Revision, after.Revision);
        Assert.Equal(["To do", "Empty"], after.Lists.Select(l => l.Name));
        Assert.Equal(["Untouched"], after.Lists[0].Cards.Select(c => c.Title));
        Assert.Equal(before.Members, after.Members);
    }

    [Fact]
    public async Task A_viewer_reads_the_board_cards_comments_members_and_the_archive()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var card = await board.AddCardAsync("To do", "Look");
        var old = await board.AddCardAsync("To do", "Old");
        (await board.ArchiveAsync(old)).EnsureSuccessStatusCode();
        (await board.Owner.SendAsync(
            HttpMethod.Post, $"{board.Url}/cards/{card}/comments", new CreateCommentRequest("Read me")))
            .EnsureSuccessStatusCode();
        using var viewer = await board.AddMemberAsync(app.Server, "Vera Viewer", BoardRole.Viewer);

        var seen = await viewer.Browser.GetAsync<BoardDto>(board.Url);
        var opened = await viewer.Browser.GetAsync<CardDetailDto>($"{board.Url}/cards/{card}");
        var archive = await viewer.Browser.GetAsync<List<ArchivedCardDto>>($"{board.Url}/archive");

        Assert.Equal(BoardRole.Viewer, seen.Role);
        Assert.Equal([BoardRole.Owner, BoardRole.Viewer], seen.Members.Select(m => m.Role));
        Assert.Equal(["Look"], seen.Lists[0].Cards.Select(c => c.Title));
        Assert.Equal(["Read me"], opened.Comments.Select(c => c.Text));
        Assert.Equal(["Old"], archive.Select(c => c.Title));
    }

    [Fact]
    public async Task The_owner_changes_a_role_and_the_assignments_stay()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var card = await board.AddCardAsync("To do", "Theirs");
        using var member = await board.AddMemberAsync(app.Server, "Mia Member");
        var opened = await board.OpenAsync(card);
        (await board.SaveAsync(card, opened.Unchanged() with { AssigneeIds = [member.Id] })).EnsureSuccessStatusCode();

        (await SetRoleAsync(board.Owner, board, member.Id, BoardRole.Viewer)).EnsureSuccessStatusCode();
        var refused = await member.Browser.SendAsync(
            HttpMethod.Post, $"{board.Url}/lists", new ListNameRequest("No"));
        var asViewer = await member.Browser.GetAsync<BoardDto>(board.Url);
        (await SetRoleAsync(board.Owner, board, member.Id, BoardRole.Editor)).EnsureSuccessStatusCode();
        var allowed = await member.Browser.SendAsync(
            HttpMethod.Post, $"{board.Url}/lists", new ListNameRequest("Yes"));

        Assert.Equal((HttpStatusCode.Forbidden, ErrorCodes.Viewer), await refused.RefusalAsync());
        Assert.Equal(BoardRole.Viewer, asViewer.Role);
        Assert.Equal([member.Id], asViewer.Lists[0].Cards[0].AssigneeIds);
        Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
        Assert.Equal([member.Id], (await board.CardAsync("Theirs")).AssigneeIds);
    }

    [Fact]
    public async Task A_viewer_can_be_assigned_to_a_card()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var card = await board.AddCardAsync("To do", "Watch");
        using var viewer = await board.AddMemberAsync(app.Server, "Vera Viewer", BoardRole.Viewer);
        var opened = await board.OpenAsync(card);

        (await board.SaveAsync(card, opened.Unchanged() with { AssigneeIds = [viewer.Id] })).EnsureSuccessStatusCode();

        Assert.Equal([viewer.Id], (await board.CardAsync("Watch")).AssigneeIds);
    }

    [Fact]
    public async Task Only_the_owner_changes_roles_and_never_the_owners_own()
    {
        using var board = await TestBoard.CreateAsync(app.Server);
        using var member = await board.AddMemberAsync(app.Server, "Mia Member");
        var owner = (await board.ReadAsync()).Members[0].Id;

        var byMember = await SetRoleAsync(member.Browser, board, member.Id, BoardRole.Viewer);
        var ownRole = await SetRoleAsync(board.Owner, board, owner, BoardRole.Viewer);
        var toOwner = await SetRoleAsync(board.Owner, board, member.Id, BoardRole.Owner);
        var none = await SetRoleAsync(board.Owner, board, member.Id, null);
        var stranger = await SetRoleAsync(board.Owner, board, Guid.NewGuid(), BoardRole.Viewer);
        var addedAsOwner = await board.Owner.SendAsync(
            HttpMethod.Post, $"{board.Url}/members", new AddMemberRequest("carol@example.test", BoardRole.Owner));

        Assert.Equal((HttpStatusCode.Forbidden, ErrorCodes.OwnerOnly), await byMember.RefusalAsync());
        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await ownRole.RefusalAsync());
        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await toOwner.RefusalAsync());
        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await none.RefusalAsync());
        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.NotFound), await stranger.RefusalAsync());
        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await addedAsOwner.RefusalAsync());
        Assert.Equal([BoardRole.Owner, BoardRole.Editor], (await board.ReadAsync()).Members.Select(m => m.Role));
    }

    [Fact]
    public async Task A_change_that_waits_while_its_maker_becomes_a_viewer_is_refused()
    {
        using var board = await TestBoard.CreateAsync(app.Server);
        using var member = await board.AddMemberAsync(app.Server, "Mia Member");
        await member.Browser.TokenAsync();
        await using var connection = new NpgsqlConnection(app.ConnectionString);
        await connection.OpenAsync(Cancellation);
        await using var transaction = await connection.BeginTransactionAsync(Cancellation);
        async Task ExecuteAsync(string sql)
        {
            await using var command = new NpgsqlCommand(sql, connection, transaction);
            await command.ExecuteNonQueryAsync(Cancellation);
        }

        // Another change holds the board, as the owner's change of the role would.
        await ExecuteAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = '{board.Id}' FOR UPDATE""");
        var change = member.Browser.SendAsync(HttpMethod.Post, $"{board.Url}/lists", new ListNameRequest("Late"));
        await Task.Delay(500, Cancellation);
        Assert.False(change.IsCompleted);
        await ExecuteAsync($"""UPDATE "BoardMembers" SET "IsViewer" = true WHERE "UserId" = '{member.Id}'""");
        await transaction.CommitAsync(Cancellation);

        Assert.Equal((HttpStatusCode.Forbidden, ErrorCodes.Viewer), await (await change).RefusalAsync());
        Assert.Empty((await board.ReadAsync()).Lists);
    }
}

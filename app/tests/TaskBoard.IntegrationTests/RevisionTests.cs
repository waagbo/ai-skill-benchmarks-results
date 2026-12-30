using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

/// <summary>The number by which an open board knows that it has changed.</summary>
public sealed class RevisionTests(AppFixture app)
{
    private static async Task<long> RevisionAsync(Browser who, TestBoard board) =>
        (await who.GetAsync<RevisionDto>($"{board.Url}/revision")).Revision;

    [Fact]
    public async Task Every_change_to_a_board_raises_its_revision()
    {
        using var board = await TestBoard.CreateAsync(app.Server);
        using var member = await board.AddMemberAsync(app.Server, "Mia Member");
        var last = await RevisionAsync(board.Owner, board);

        async Task RaisesAsync(string what, Func<Task> change)
        {
            await change();
            var now = await RevisionAsync(member.Browser, board);
            Assert.True(now > last, $"{what} did not raise the revision.");
            Assert.Equal(now, (await board.ReadAsync()).Revision);
            last = now;
        }

        async Task SendAsync(HttpMethod method, string path, object? body = null) =>
            (await board.Owner.SendAsync(method, $"{board.Url}/{path}", body)).EnsureSuccessStatusCode();

        Guid list = default, other = default, card = default, comment = default, label = default;
        await RaisesAsync("A new list", async () => list = await board.AddListAsync("To do"));
        await RaisesAsync("Another list", async () => other = await board.AddListAsync("Done"));
        await RaisesAsync("A new card", async () => card = await board.AddCardAsync("To do", "Work"));
        await RaisesAsync("A rename", () => SendAsync(HttpMethod.Put, $"lists/{list}/name", new ListNameRequest("Now")));
        await RaisesAsync("A list move", () => SendAsync(HttpMethod.Post, $"lists/{other}/move", new MoveListRequest(false)));
        await RaisesAsync("A new label", async () => label = await (await board.Owner.SendAsync(
            HttpMethod.Post, $"{board.Url}/labels", new CreateLabelRequest("Red", LabelColor.Pink))).IdAsync());
        await RaisesAsync("A label rename", () =>
            SendAsync(HttpMethod.Put, $"labels/{label}", new RenameLabelRequest("Rose")));
        await RaisesAsync("A save", async () =>
            (await board.SaveAsync(card, (await board.OpenAsync(card)).Unchanged() with { Title = "Done work" }))
                .EnsureSuccessStatusCode());
        await RaisesAsync("A drag", async () =>
            (await board.DragAsync("Done work", "Done")).EnsureSuccessStatusCode());
        await RaisesAsync("A comment", async () => comment = await (await board.Owner.SendAsync(
            HttpMethod.Post, $"{board.Url}/cards/{card}/comments", new CreateCommentRequest("Note"))).IdAsync());
        await RaisesAsync("A deleted comment", () => SendAsync(HttpMethod.Delete, $"cards/{card}/comments/{comment}"));
        await RaisesAsync("An archived card", () => SendAsync(HttpMethod.Post, $"cards/{card}/archive"));
        await RaisesAsync("A restored card", () => SendAsync(HttpMethod.Post, $"cards/{card}/restore"));
        await RaisesAsync("A removed list", () => SendAsync(HttpMethod.Delete, $"lists/{list}"));
        await RaisesAsync("A role", () =>
            SendAsync(HttpMethod.Put, $"members/{member.Id}/role", new SetRoleRequest(BoardRole.Viewer)));
        using var second = await board.AddMemberAsync(app.Server, "Second Member");
        await RaisesAsync("A removed member", () => SendAsync(HttpMethod.Delete, $"members/{second.Id}"));

        // Reading, and asking for what is already so, change nothing.
        await board.ReadAsync();
        await board.OpenAsync(card);
        await SendAsync(HttpMethod.Delete, $"cards/{card}/comments/{comment}");
        await SendAsync(HttpMethod.Post, $"cards/{card}/restore");
        await SendAsync(HttpMethod.Delete, $"members/{second.Id}");
        Assert.Equal(last, await RevisionAsync(member.Browser, board));
    }

    [Fact]
    public async Task A_removed_member_and_a_deleted_board_give_no_revision()
    {
        using var board = await TestBoard.CreateAsync(app.Server);
        using var member = await board.AddMemberAsync(app.Server, "Mia Member");
        using var viewer = await board.AddMemberAsync(app.Server, "Vera Viewer", BoardRole.Viewer);
        await RevisionAsync(viewer.Browser, board);
        (await board.Owner.SendAsync(HttpMethod.Delete, $"{board.Url}/members/{member.Id}")).EnsureSuccessStatusCode();

        var removed = await member.Browser.SendAsync(HttpMethod.Get, $"{board.Url}/revision");
        (await board.Owner.SendAsync(HttpMethod.Delete, board.Url)).EnsureSuccessStatusCode();
        var deleted = await viewer.Browser.SendAsync(HttpMethod.Get, $"{board.Url}/revision");

        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.BoardNotFound), await removed.RefusalAsync());
        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.BoardNotFound), await deleted.RefusalAsync());
    }
}

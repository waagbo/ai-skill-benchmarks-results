using System.Net;
using System.Net.Http.Json;

using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class HardeningTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Signing_in_again_starts_a_new_session_and_ends_the_old_one()
    {
        var cookies = new CookieContainer();
        using var client = app.Client(cookies);
        (await client.SignInAsync(Api.Alice)).EnsureSuccessStatusCode();
        var copy = new CookieContainer();
        foreach (Cookie cookie in cookies.GetCookies(app.BaseAddress))
        {
            copy.Add(app.BaseAddress, new Cookie(cookie.Name, cookie.Value));
        }

        (await client.SignInAsync(Api.Bob)).EnsureSuccessStatusCode();

        using var holderOfOldCookie = app.Client(copy);
        Assert.Equal(HttpStatusCode.Unauthorized, (await holderOfOldCookie.GetAsync("/api/auth/me", Ct)).StatusCode);
        Assert.Contains("Bob Lind", await client.GetStringAsync("/api/auth/me", Ct));
    }

    [Fact]
    public async Task A_changed_security_stamp_ends_the_session()
    {
        using var client = await app.SignedInAsync(Api.Bob);

        await app.ExecuteAsync("""UPDATE "AspNetUsers" SET "SecurityStamp" = gen_random_uuid()::text WHERE "Email" = 'bob@example.test'""");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me", Ct)).StatusCode);
    }

    [Fact]
    public async Task A_write_queued_behind_the_removal_of_its_author_is_refused()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        using var bob = await app.SignedInAsync(Api.Bob);
        var board = await alice.CreateBoardAsync("Race");
        var list = await alice.AddListAsync(board.Id, "List");
        (await alice.PostAsJsonAsync($"/api/boards/{board.Id}/members", new AddMemberRequest(Api.Bob), Ct)).EnsureSuccessStatusCode();

        // Hold the board as a member removal does, let Bob's request queue behind it, then remove Bob.
        await using var connection = await app.OpenDatabaseAsync();
        await using var removal = await connection.BeginTransactionAsync(Ct);
        await AppFixture.ExecuteAsync(connection, $"""SELECT 1 FROM "Boards" WHERE "Id" = '{board.Id}' FOR UPDATE""");
        var write = bob.PostAsJsonAsync($"/api/lists/{list}/cards", new AddCardRequest("Too late"), Ct);
        await app.WaitForBlockedQueryAsync();
        await AppFixture.ExecuteAsync(
            connection,
            $"""DELETE FROM "Membership" WHERE "BoardId" = '{board.Id}' AND "UserId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = '{Api.Bob}')""");
        await removal.CommitAsync(Ct);

        Assert.Equal(HttpStatusCode.NotFound, (await write).StatusCode);
        Assert.Empty((await alice.BoardAsync(board.Id)).Lists[0].Cards);
    }

    [Theory]
    [InlineData("{\"name\":\"a\\u0000b\"}", "/api/boards")]
    [InlineData("{\"email\":\"a\\u0000@example.test\",\"password\":\"x\"}", "/api/auth/sign-in")]
    public async Task Text_the_database_cannot_hold_is_refused_not_crashed_on(string json, string url)
    {
        using var alice = await app.SignedInAsync(Api.Alice);

        var response = await alice.PostAsync(url, new StringContent(json, System.Text.Encoding.UTF8, "application/json"), Ct);

        Assert.InRange((int)response.StatusCode, 400, 401);
    }

    [Fact]
    public async Task A_null_checklist_item_is_refused()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.CreateBoardAsync("Nulls");
        var id = await alice.AddCardAsync(await alice.AddListAsync(board.Id, "List"), "Card");
        var card = (await alice.GetFromJsonAsync<CardDto>($"/api/cards/{id}", Ct))!;

        var response = await alice.PutAsJsonAsync($"/api/cards/{id}", SaveCardRequest.From(card) with { Checklist = [null!] }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Another_host_name_is_refused()
    {
        using var client = app.Client();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Host = "evil.example";

        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(request, Ct)).StatusCode);
    }
}

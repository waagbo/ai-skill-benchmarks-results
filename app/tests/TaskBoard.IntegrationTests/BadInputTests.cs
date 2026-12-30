using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class BadInputTests(PostgresServer postgres)
{
    private const string Nul = "a\0b";
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    [Fact]
    public async Task A_character_the_database_cannot_store_is_refused_not_a_server_error()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Design the pricing page");
        var url = $"/api/boards/{board.Id}";

        HttpResponseMessage[] responses =
        [
            await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest(Nul), Ct),
            await alice.PostAsJsonAsync($"{url}/lists", new ListNameRequest(Nul), Ct),
            await alice.PostAsJsonAsync($"{url}/labels", new CreateLabelRequest(Nul, LabelColor.Teal), Ct),
            await alice.PostAsJsonAsync($"{url}/members", new AddMemberRequest(Nul), Ct),
            await alice.SaveAsync(board, card, card.Unchanged() with { Title = Nul }),
            await alice.SaveAsync(board, card, card.Unchanged() with { Description = Nul }),
            await alice.SaveAsync(board, card, card.Unchanged() with { Checklist = [new(null, Nul, false)] }),
        ];
        var signIn = await app.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(Nul, Nul), Ct);

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
        Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
    }

    [Theory]
    [InlineData("a\\uFFFEb@example.test")] // a noncharacter, which Unicode normalisation refuses
    [InlineData("a\\uD800b@example.test")] // half of a surrogate pair
    public async Task An_address_that_is_not_valid_text_is_refused_not_a_server_error(string escapedEmail)
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        StringContent Json(string body) => new(body, System.Text.Encoding.UTF8, "application/json");

        var signIn = await app.CreateClient().PostAsync(
            "/api/auth/login", Json($$"""{"email":"{{escapedEmail}}","password":"x"}"""), Ct);
        var add = await alice.PostAsync($"/api/boards/{board.Id}/members", Json($$"""{"email":"{{escapedEmail}}"}"""), Ct);

        Assert.Contains(signIn.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.Unauthorized });
        Assert.Equal(HttpStatusCode.BadRequest, add.StatusCode);
    }

    [Fact]
    public async Task A_missing_checklist_item_is_refused_not_a_server_error()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Design the pricing page");

        var response = await alice.SaveAsync(board, card, card.Unchanged() with { Checklist = [null!] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sending_a_card_to_a_list_that_was_just_removed_says_so(bool byMoving)
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Design the pricing page");
        var gone = await (await alice.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new ListNameRequest("Gone"), Ct))
            .Content.ReadFromJsonAsync<ListDto>(Ct);
        await alice.DeleteAsync($"/api/boards/{board.Id}/lists/{gone!.Id}", Ct);

        var response = byMoving
            ? await alice.PostAsJsonAsync($"/api/boards/{board.Id}/cards/{card.Id}/move", new MoveCardRequest(gone.Id, 0, 1), Ct)
            : await alice.SaveAsync(board, card, card.Unchanged() with { ListId = gone.Id });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(CardMessages.ListRemoved, await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Saving_a_card_unchanged_after_an_assignee_was_removed_is_still_not_a_change()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Move the blog to the new CMS");
        var (aliceId, bobId) = (board.Members[0].UserId, board.Members[1].UserId);
        await alice.SaveAsync(board, card, card.Unchanged() with { AssigneeIds = [bobId, aliceId] });
        await alice.DeleteAsync($"/api/boards/{board.Id}/members/{bobId}", Ct);
        var before = (await alice.BoardAsync(board.Id)).Card(card.Title);

        await alice.SaveAsync(board, before, before.Unchanged());

        Assert.Equal(before.Version, (await alice.BoardAsync(board.Id)).Card(card.Title).Version);
    }
}

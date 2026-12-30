using System.Net;
using System.Net.Http.Json;
using System.Text;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class RobustnessTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // A read that mixes two moments can show a card without its checklist, and saving that
    // card would then delete the checklist for good.
    [Fact]
    public async Task A_board_read_while_cards_move_is_complete()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "One", "Two");
        var me = (await BoardAsync(client, board)).Members.Single().UserId;
        var label = (await BoardAsync(client, board)).Labels[0].Id;
        var cards = new List<CardDto>();
        for (var i = 0; i < 4; i++)
        {
            var card = await app.AddCardAsync(client, lists[0], $"Card {i}");
            await client.PutAsJsonAsync($"/api/cards/{card.Id}", UpdateCardRequest.From(card) with
            {
                Checklist = [new(null, "item", false)],
                LabelIds = [label],
                AssigneeIds = [me],
            }, Ct);
            cards.Add(card);
        }

        var incomplete = 0;
        using var stop = new CancellationTokenSource();
        var mover = Task.Run(async () =>
        {
            var version = 2;
            for (var i = 0; !stop.IsCancellationRequested; i++)
            {
                var response = await client.PostAsJsonAsync(
                    $"/api/cards/{cards[0].Id}/move", new MoveCardRequest(lists[(i + 1) % 2], null, version++), Ct);
                response.EnsureSuccessStatusCode();
            }
        }, Ct);

        for (var read = 0; read < 150; read++)
        {
            var seen = (await BoardAsync(client, board)).Lists.SelectMany(l => l.Cards).ToList();
            incomplete += seen.Count != 4
                || seen.Any(c => c.Checklist.Count != 1 || c.LabelIds.Count != 1 || c.AssigneeIds.Count != 1)
                    ? 1
                    : 0;
        }

        await stop.CancelAsync();
        await mover;
        Assert.Equal(0, incomplete);
    }

    [Theory]
    [InlineData("""{"version":1,"title":"x","listId":"LIST"}""")]
    [InlineData("""{"version":1,"title":"x","description":null,"listId":"LIST","dueDate":null,"checklist":[],"labelIds":[],"assigneeIds":[]}""")]
    [InlineData("""{"version":1,"title":"x","description":"","listId":"LIST","dueDate":null,"checklist":null,"labelIds":[],"assigneeIds":[]}""")]
    [InlineData("""{"version":1,"title":"x","description":"","listId":"LIST","dueDate":null,"checklist":[null],"labelIds":[],"assigneeIds":[]}""")]
    [InlineData("""{"version":1,"title":"x","description":"a\u0000b","listId":"LIST","dueDate":null,"checklist":[],"labelIds":[],"assigneeIds":[]}""")]
    public async Task A_save_with_missing_or_unusable_values_is_refused_and_erases_nothing(string body)
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo");
        var card = await app.AddCardAsync(client, lists[0], "Precious");
        await client.PutAsJsonAsync(
            $"/api/cards/{card.Id}", UpdateCardRequest.From(card) with { Description = "Keep this" }, Ct);
        var json = body.Replace("LIST", lists[0].ToString()).Replace("\"version\":1", "\"version\":2");

        var response = await client.PutAsync($"/api/cards/{card.Id}", Json(json), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Keep this", (await BoardAsync(client, board)).Lists[0].Cards[0].Description);
    }

    [Fact]
    public async Task A_nul_character_is_refused_rather_than_breaking_the_database_call()
    {
        using var client = await app.SignInAsync("bob@example.test");
        using var anonymous = app.CreateApiClient();
        var board = await app.CreateBoardAsync(client);

        var name = await client.PostAsync("/api/boards", Json("""{"name":"a\u0000b"}"""), Ct);
        var member = await client.PostAsync(
            $"/api/boards/{board.Id}/members", Json("""{"email":"a\u0000@example.test"}"""), Ct);
        var login = await anonymous.PostAsync(
            "/api/auth/login", Json("""{"email":"a\u0000@example.test","password":"p"}"""), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, name.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, member.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static async Task<BoardDetail> BoardAsync(HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{boardId}", Ct))!;
}

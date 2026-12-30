using System.Net;
using System.Net.Http.Json;

namespace TaskBoard.IntegrationTests;

/// <summary>A browser-like client: keeps cookies and sends the header the API requires for changes.</summary>
public static class Api
{
    public const string Password = "Passw0rd!";
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";

    public static HttpClient Client(this AppFixture app, CookieContainer? cookies = null)
    {
        var handler = new HttpClientHandler { CookieContainer = cookies ?? new CookieContainer(), AllowAutoRedirect = false };
        var client = new HttpClient(handler) { BaseAddress = app.BaseAddress };
        client.DefaultRequestHeaders.Add("X-TaskBoard", "1");
        return client;
    }

    public static Task<HttpResponseMessage> SignInAsync(this HttpClient client, string email, string password = Password) =>
        client.PostAsJsonAsync("/api/auth/sign-in", new { email, password }, TestContext.Current.CancellationToken);

    public static async Task<HttpClient> SignedInAsync(this AppFixture app, string email)
    {
        var client = app.Client();
        (await client.SignInAsync(email)).EnsureSuccessStatusCode();
        return client;
    }
}

public static class BoardApi
{
    public static async Task<TaskBoard.Shared.BoardDto> BoardAsync(this HttpClient client, Guid id) =>
        (await client.GetFromJsonAsync<TaskBoard.Shared.BoardDto>($"/api/boards/{id}", TestContext.Current.CancellationToken))!;

    public static async Task<Guid> AddListAsync(this HttpClient client, Guid boardId, string name)
    {
        var response = await client.PostAsJsonAsync($"/api/boards/{boardId}/lists", new TaskBoard.Shared.ListNameRequest(name), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskBoard.Shared.CreatedDto>(TestContext.Current.CancellationToken))!.Id;
    }

    public static async Task<Guid> AddCardAsync(this HttpClient client, Guid listId, string title)
    {
        var response = await client.PostAsJsonAsync($"/api/lists/{listId}/cards", new TaskBoard.Shared.AddCardRequest(title), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskBoard.Shared.CreatedDto>(TestContext.Current.CancellationToken))!.Id;
    }

    public static async Task<TaskBoard.Shared.BoardDto> SeededBoardAsync(this HttpClient client)
    {
        var ct = TestContext.Current.CancellationToken;
        var boards = await client.GetFromJsonAsync<TaskBoard.Shared.BoardSummaryDto[]>("/api/boards", ct);
        var id = boards!.Single(board => board.Name == "Website relaunch").Id;
        return (await client.GetFromJsonAsync<TaskBoard.Shared.BoardDto>($"/api/boards/{id}", ct))!;
    }

    public static async Task<TaskBoard.Shared.BoardSummaryDto> CreateBoardAsync(this HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/boards", new TaskBoard.Shared.CreateBoardRequest(name), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskBoard.Shared.BoardSummaryDto>(TestContext.Current.CancellationToken))!;
    }
}

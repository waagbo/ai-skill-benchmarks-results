using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

public static class ApiExtensions
{
    public static async Task<Guid> CreateAsync<T>(this HttpClient client, string uri, T body)
    {
        using var response = await client.PostAsJsonAsync(uri, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreatedDto>())!.Id;
    }

    public static Task<Guid> CreateBoardAsync(this HttpClient client, string name = "Test board") =>
        client.CreateAsync("api/boards", new CreateBoardRequest(name));

    public static Task<Guid> CreateListAsync(this HttpClient client, Guid board, string name) =>
        client.CreateAsync($"api/boards/{board}/lists", new CreateListRequest(name));

    public static Task<Guid> CreateCardAsync(this HttpClient client, Guid board, Guid list, string title) =>
        client.CreateAsync($"api/boards/{board}/lists/{list}/cards", new CreateCardRequest(title));

    public static async Task<BoardDto> BoardAsync(this HttpClient client, Guid board) =>
        (await client.GetFromJsonAsync<BoardDto>($"api/boards/{board}"))!;

    public static async Task<CardDto> CardAsync(this HttpClient client, Guid board, Guid card) =>
        (await client.GetFromJsonAsync<CardDto>($"api/boards/{board}/cards/{card}"))!;

    public static UpdateCardRequest ToUpdate(this CardDto card) => new(
        card.Title, card.Description, null, card.DueDate, card.LabelIds, card.AssigneeIds, card.Checklist,
        card.Version);

    public static async Task<HttpStatusCode> StatusAsync(this Task<HttpResponseMessage> request)
    {
        using var response = await request;
        return response.StatusCode;
    }
}

using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Tests;

/// <summary>Shorthand for the calls the tests make over and over.</summary>
public static class ApiClientExtensions
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    public static async Task<BoardDto> GetBoardAsync(this HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}", Cancel))!;

    public static async Task<BoardDto> GetSeededBoardAsync(this HttpClient client)
    {
        var boards = await client.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", Cancel);
        return await client.GetBoardAsync(boards!.Single(b => b.Name == "Website relaunch").Id);
    }

    public static async Task<BoardDto> SendForBoardAsync(
        this HttpClient client, HttpMethod method, string uri, object? body = null)
    {
        var response = await client.SendForResponseAsync(method, uri, body);
        Assert.True(
            response.IsSuccessStatusCode,
            $"{method} {uri}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync(Cancel)}");
        return (await response.Content.ReadFromJsonAsync<BoardDto>(Cancel))!;
    }

    public static Task<HttpResponseMessage> SendForResponseAsync(
        this HttpClient client, HttpMethod method, string uri, object? body = null) =>
        client.SendAsync(
            new HttpRequestMessage(method, uri) { Content = body is null ? null : JsonContent.Create(body, body.GetType()) },
            Cancel);

    public static async Task AssertStatusAsync(
        this HttpClient client, HttpStatusCode expected, HttpMethod method, string uri, object? body = null)
    {
        var response = await client.SendForResponseAsync(method, uri, body);
        Assert.True(response.StatusCode == expected, $"{method} {uri}: expected {expected}, got {response.StatusCode}");
    }

    public static CardDto Card(this BoardDto board, string title) =>
        board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    public static ListDto List(this BoardDto board, string name) => board.Lists.Single(l => l.Name == name);

    public static IEnumerable<string> Titles(this BoardDto board, string list) => board.List(list).Cards.Select(c => c.Title);

    /// <summary>An update that changes nothing; tests override the parts they care about.</summary>
    public static UpdateCardRequest Unchanged(this CardDto card) => new(
        card.Version,
        card.Title,
        card.Description,
        card.DueDate,
        MoveToListId: null,
        card.LabelIds,
        card.AssigneeIds,
        card.Checklist);
}

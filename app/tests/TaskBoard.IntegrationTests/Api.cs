using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

/// <summary>Shorthand for the calls that several tests make.</summary>
public static class Api
{
    public static async Task<BoardDto> BoardAsync(this HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}"))!;

    public static async Task<BoardDto> SeededBoardAsync(this HttpClient client)
    {
        var boards = await client.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards");
        return await client.BoardAsync(boards!.First(b => b.Name == "Website relaunch").Id);
    }

    public static async Task<BoardDto> CreateBoardAsync(this HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/boards", new NameRequest(name));
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<BoardSummaryDto>();
        return await client.BoardAsync(created!.Id);
    }
}

public static class ListAndCardApi
{
    public static async Task<Guid> AddListAsync(this HttpClient client, Guid boardId, string name)
    {
        var response = await client.PostAsJsonAsync($"/api/boards/{boardId}/lists", new NameRequest(name));
        response.EnsureSuccessStatusCode();
        return (await client.BoardAsync(boardId)).Lists[^1].Id;
    }

    public static async Task<CardDto> AddCardAsync(this HttpClient client, Guid boardId, Guid listId, string title)
    {
        var response = await client.PostAsJsonAsync($"/api/boards/{boardId}/lists/{listId}/cards", new AddCardRequest(title));
        response.EnsureSuccessStatusCode();
        return (await client.BoardAsync(boardId)).Lists.Single(l => l.Id == listId).Cards[^1];
    }
}

public static class MoveApi
{
    public static Task<HttpResponseMessage> MoveAsync(
        this HttpClient client, Guid boardId, CardDto card, Guid listId, Guid? beforeCardId) =>
        client.PutAsJsonAsync($"/api/boards/{boardId}/cards/{card.Id}/position", new MoveCardRequest(card.Version, listId, beforeCardId));
}

public static class SaveApi
{
    /// <summary>A save that changes nothing, to be adjusted with <c>with</c>.</summary>
    public static SaveCardRequest Edit(this CardDto card, Guid listId) =>
        new(card.Version, card.Title, card.Description, card.DueDate, listId, null,
            card.LabelIds, card.AssigneeIds, [.. card.Checklist.Select(i => new SaveChecklistItem(i.Id, i.Text, i.Done))]);

    public static Task<HttpResponseMessage> SaveAsync(
        this HttpClient client, Guid boardId, CardDto card, SaveCardRequest request) =>
        client.PutAsJsonAsync($"/api/boards/{boardId}/cards/{card.Id}", request);
}

public static class ArchiveApi
{
    public static Task<HttpResponseMessage> ArchiveAsync(this HttpClient client, Guid boardId, CardDto card) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/cards/{card.Id}/archive", new ArchiveCardRequest(card.Version));

    public static Task<HttpResponseMessage> RestoreAsync(this HttpClient client, Guid boardId, CardDto card, Guid? listId) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/cards/{card.Id}/restore", new RestoreCardRequest(card.Version, listId));

    public static async Task<ArchivedCardDto[]> ArchivedAsync(this HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<ArchivedCardDto[]>($"/api/boards/{boardId}/archive"))!;
}

public static class MemberApi
{
    public static Task<HttpResponseMessage> AddMemberAsync(this HttpClient client, Guid boardId, string email) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/members", new AddMemberRequest(email));
}

using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Api.Tests;

/// <summary>Member requests as the client application sends them.</summary>
public static class MemberClient
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> PostMemberAsync(this HttpClient client, Guid boardId, string? email) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/members", new { email }, Ct);

    /// <summary>Adds an existing User to a Board that the signed-in User owns.</summary>
    public static async Task<BoardMember> AddMemberAsync(this HttpClient client, Guid boardId, string email)
    {
        var response = await client.PostMemberAsync(boardId, email);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BoardMember>(Ct))!;
    }

    public static Task<HttpResponseMessage> DeleteMemberAsync(this HttpClient client, Guid boardId, Guid userId) =>
        client.DeleteAsync($"/api/boards/{boardId}/members/{userId}", Ct);
}

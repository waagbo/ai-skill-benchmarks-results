using System.Net.Http.Json;

namespace TaskBoard.Client.Api;

public static class ProblemResponses
{
    /// <summary>The server's explanation of a refused write.</summary>
    public static async Task<string?> ReadDetailAsync(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Problem>())?.Detail;

    private sealed record Problem(string? Detail);
}

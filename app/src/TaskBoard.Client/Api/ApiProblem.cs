using System.Net.Http.Json;

namespace TaskBoard.Client.Api;

/// <summary>The body of a refused request.</summary>
public record ApiProblem(string? Title, Dictionary<string, string[]>? Errors)
{
    /// <summary>The first validation message, if the refusal has any.</summary>
    public string? FirstError => Errors?.Values.SelectMany(e => e).FirstOrDefault();

    public static async Task<ApiProblem?> ReadAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<ApiProblem>();
}

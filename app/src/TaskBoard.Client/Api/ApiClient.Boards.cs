using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

public sealed partial class ApiClient
{
    public async Task<IReadOnlyList<BoardSummaryDto>> GetBoardsAsync() =>
        (await http.GetFromJsonAsync<BoardSummaryDto[]>("api/boards"))!;

    public async Task<BoardSummaryDto> CreateBoardAsync(string name)
    {
        var response = await http.PostAsJsonAsync("api/boards", new CreateBoardRequest(name));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BoardSummaryDto>())!;
    }

    /// <summary>Null when there is no such Board for this User.</summary>
    public Task<BoardDto?> GetBoardAsync(Guid id) => GetOrNullAsync<BoardDto>($"api/boards/{id}");

    public async Task DeleteBoardAsync(Guid id) => EnsureDoneOrGone(await http.DeleteAsync($"api/boards/{id}"));
}

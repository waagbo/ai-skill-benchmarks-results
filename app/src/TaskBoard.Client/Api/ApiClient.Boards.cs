using System.Net;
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
    public async Task<BoardDto?> GetBoardAsync(Guid id)
    {
        var response = await http.GetAsync($"api/boards/{id}");
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BoardDto>();
    }

    public async Task DeleteBoardAsync(Guid id) => MadeUnlessOvertaken(await http.DeleteAsync($"api/boards/{id}"));
}

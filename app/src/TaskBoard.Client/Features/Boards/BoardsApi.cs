using System.Net.Http.Json;
using TaskBoard.Client.Api;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Features.Boards;

public sealed class BoardsApi(HttpClient http) : IApiClient
{
    public Task<List<BoardSummary>> ListAsync() => http.GetAsync("api/boards").ReadAsync<List<BoardSummary>>();

    public Task<BoardSummary> CreateAsync(string name) =>
        http.PostAsJsonAsync("api/boards", new CreateBoardRequest(name)).ReadAsync<BoardSummary>();

    public Task<BoardView> GetAsync(Guid boardId) => http.GetAsync($"api/boards/{boardId}").ReadAsync<BoardView>();

    public Task DeleteAsync(Guid boardId) => http.DeleteAsync($"api/boards/{boardId}").EnsureSucceededAsync();
}

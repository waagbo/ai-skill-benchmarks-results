using System.Net.Http.Json;
using TaskBoard.Client.Api;
using TaskBoard.Contracts;
using TaskBoard.Rules;

namespace TaskBoard.Client.Features.Labels;

public sealed class LabelsApi(HttpClient http) : IApiClient
{
    public Task AddAsync(Guid boardId, string name, LabelColour colour) =>
        http.PostAsJsonAsync($"api/boards/{boardId}/labels", new AddLabelRequest(name, colour)).EnsureSucceededAsync();

    public Task RenameAsync(Guid boardId, Guid labelId, string name) =>
        http.PutAsJsonAsync($"api/boards/{boardId}/labels/{labelId}", new RenameLabelRequest(name))
            .EnsureSucceededAsync();
}

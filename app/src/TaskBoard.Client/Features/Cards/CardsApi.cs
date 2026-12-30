using System.Net.Http.Json;
using TaskBoard.Client.Api;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Features.Cards;

public sealed class CardsApi(HttpClient http) : IApiClient
{
    public Task AddAsync(Guid boardId, Guid listId, string title) =>
        http.PostAsJsonAsync($"api/boards/{boardId}/cards", new AddCardRequest(listId, title)).EnsureSucceededAsync();

    public Task<CardData> GetAsync(Guid boardId, Guid cardId) =>
        http.GetAsync($"api/boards/{boardId}/cards/{cardId}").ReadAsync<CardData>();

    public Task SaveAsync(Guid boardId, CardData card) =>
        http.PutAsJsonAsync($"api/boards/{boardId}/cards/{card.Id}", card).EnsureSucceededAsync();

    public Task MoveAsync(Guid boardId, Guid cardId, Guid listId, Guid? beforeCardId) =>
        http.PostAsJsonAsync($"api/boards/{boardId}/cards/{cardId}/move", new MoveCardRequest(listId, beforeCardId))
            .EnsureSucceededAsync();
}

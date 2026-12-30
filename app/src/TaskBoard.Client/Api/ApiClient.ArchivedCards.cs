using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

public sealed partial class ApiClient
{
    /// <summary>Null when archived, else why the server refused.</summary>
    public async Task<string?> ArchiveCardAsync(Guid boardId, Guid cardId, int version) =>
        await CardRefusalOfAsync(await http.PostAsJsonAsync(
            $"api/boards/{boardId}/cards/{cardId}/archive", new ArchiveCardRequest { Version = version }));

    /// <summary>The one archived last first. Null when the User has lost the Board.</summary>
    public async Task<IReadOnlyList<ArchivedCardDto>?> GetArchivedCardsAsync(Guid boardId) =>
        await GetOrNullAsync<ArchivedCardDto[]>($"api/boards/{boardId}/archived-cards");

    /// <summary>Accepts NotFound: someone else has restored it already.</summary>
    public async Task RestoreCardAsync(Guid boardId, Guid cardId) =>
        EnsureDoneOrGone(await http.PostAsync($"api/boards/{boardId}/cards/{cardId}/restore", null));
}

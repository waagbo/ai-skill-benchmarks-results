using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

/// <summary>A new board owned by the given client, with helpers that fail the test when a call fails.</summary>
public sealed class TestBoard(HttpClient client, Guid id)
{
    public Guid Id { get; } = id;

    public string Url => $"/api/boards/{Id}";

    public static async Task<TestBoard> CreateAsync(HttpClient owner, string name = "Test board")
    {
        var response = await owner.PostAsJsonAsync("/api/boards", new NameRequest(name));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var board = await response.Content.ReadFromJsonAsync<BoardSummaryDto>();
        return new TestBoard(owner, board!.Id);
    }

    public async Task<BoardDto> ReadAsync() => (await client.GetFromJsonAsync<BoardDto>(Url))!;

    public async Task<Guid> AddListAsync(string name)
    {
        var response = await client.PostAsJsonAsync($"{Url}/lists", new NameRequest(name));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ListDto>())!.Id;
    }

    public async Task<Guid> AddCardAsync(Guid listId, string title)
    {
        var response = await client.PostAsJsonAsync($"{Url}/lists/{listId}/cards", new CreateCardRequest(title));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CardDto>())!.Id;
    }

    public async Task<Guid> AddLabelAsync(string name, LabelColour colour = LabelColour.Blue)
    {
        var response = await client.PostAsJsonAsync($"{Url}/labels", new CreateLabelRequest(name, colour));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LabelDto>())!.Id;
    }

    public async Task AddMemberAsync(string email) =>
        (await client.PostAsJsonAsync($"{Url}/members", new AddMemberRequest(email))).EnsureSuccessStatusCode();

    public async Task<CardDetailsDto> ReadCardAsync(Guid cardId) =>
        (await client.GetFromJsonAsync<CardDetailsDto>($"{Url}/cards/{cardId}"))!;

    public Task<HttpResponseMessage> UpdateCardAsync(Guid cardId, UpdateCardRequest request) =>
        client.PutAsJsonAsync($"{Url}/cards/{cardId}", request);

    public Task<HttpResponseMessage> MoveCardAsync(Guid cardId, Guid listId, Guid? beforeCardId = null) =>
        client.PutAsJsonAsync($"{Url}/cards/{cardId}/position", new MoveCardRequest(listId, beforeCardId));

    /// <summary>The titles of each list, in order, such as "To do: a, b | Done: c".</summary>
    public async Task<string> LayoutAsync() =>
        string.Join(" | ", (await ReadAsync()).Lists.Select(l => $"{l.Name}: {string.Join(", ", l.Cards.Select(c => c.Title))}".TrimEnd()));

    /// <summary>A request that changes nothing but the fields given.</summary>
    public static UpdateCardRequest Unchanged(CardDetailsDto card) => new(
        card.Title, card.Description, card.DueDate, card.LabelIds, card.AssigneeIds, card.Checklist, MoveToListId: null, card.Version);
}

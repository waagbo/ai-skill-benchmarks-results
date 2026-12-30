using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;
using TaskBoard.Rules.Filter;

namespace TaskBoard.Client.Features.Boards;

/// <summary>
/// The open Board, cascaded to every component on the board page. A component that changes what
/// <see cref="Board"/> holds calls <see cref="ReloadAsync"/>.
/// </summary>
public sealed class BoardState(Guid boardId, HttpClient http, Action changed)
{
    public Guid BoardId => boardId;

    /// <summary>Null until loaded, and again once the User can no longer see the Board.</summary>
    public BoardDetail? Board { get; private set; }

    public bool NotFound { get; private set; }

    public bool Failed { get; private set; }

    /// <summary>Which Cards the Lists show. It lasts as long as the page and is not saved.</summary>
    public CardFilter Filter { get; private set; } = CardFilter.None;

    public void Show(CardFilter filter)
    {
        Filter = filter;
        changed();
    }

    public async Task ReloadAsync()
    {
        try
        {
            using var response = await http.GetAsync($"api/boards/{boardId}");
            NotFound = response.StatusCode == HttpStatusCode.NotFound;
            Board = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<BoardDetail>() : null;
            Failed = !response.IsSuccessStatusCode && !NotFound;
        }
        catch (HttpRequestException)
        {
            Failed = true;
        }

        changed();
    }
}

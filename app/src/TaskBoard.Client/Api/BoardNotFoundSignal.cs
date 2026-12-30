using System.Net;

namespace TaskBoard.Client.Api;

/// <summary>
/// Says when something asked of a Board was answered "not found": what was asked for, or the Board itself, may be
/// gone. The Board page then reloads to see which, so a Member who has been removed leaves it whatever they tried.
/// </summary>
public sealed class BoardNotFoundSignal
{
    public event Action<Guid>? Raised;

    public void Check(HttpRequestMessage request, HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            return;
        }

        // api/boards/{boardId}[/...]. Loading the Board itself is left out: the page asks that, and acts on the answer.
        var path = request.RequestUri!.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (path is ["api", "boards", var id, ..] && Guid.TryParse(id, out var boardId)
            && !(path.Length == 3 && request.Method == HttpMethod.Get))
        {
            Raised?.Invoke(boardId);
        }
    }
}

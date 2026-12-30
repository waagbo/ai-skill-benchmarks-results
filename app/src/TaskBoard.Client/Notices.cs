namespace TaskBoard.Client;

/// <summary>A message for the page that opens next.</summary>
public sealed class Notices
{
    private string? _message;

    public void Leave(string message) => _message = message;

    public string? Take()
    {
        var message = _message;
        _message = null;
        return message;
    }
}

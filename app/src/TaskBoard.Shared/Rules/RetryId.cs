namespace TaskBoard.Shared.Rules;

/// <summary>
/// The id under which a form sends what is new. The same text keeps the same id, so that sending it again
/// after a lost answer makes nothing twice.
/// </summary>
public sealed class RetryId
{
    private Guid _id;
    private string? _text;

    public Guid For(string? text)
    {
        if (_id == Guid.Empty || text != _text)
        {
            _id = Guid.CreateVersion7();
            _text = text;
        }

        return _id;
    }

    /// <summary>The item is made: what comes next is another one.</summary>
    public void Spend() => _id = Guid.Empty;
}

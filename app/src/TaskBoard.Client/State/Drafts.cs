namespace TaskBoard.Client.State;

/// <summary>Text someone has typed and not yet sent, what it was meant for, and the list it was in.</summary>
public sealed record TypedText(string Label, string Text, Guid? ListId = null);

/// <summary>The open forms of one window or page, asked for their unsent text when it matters.</summary>
public sealed class Drafts
{
    private readonly List<(string Label, Func<string> Read, Guid? ListId)> _forms = [];

    /// <summary>A form joins with a way to read its text; it leaves when it is disposed.</summary>
    public IDisposable Add(string label, Func<string> read, Guid? list = null)
    {
        var form = (label, read, list);
        _forms.Add(form);
        return new Leaving(() => _forms.Remove(form));
    }

    public TypedText[] Read() =>
        [.. _forms.Select(f => new TypedText(f.Label, f.Read(), f.ListId)).Where(t => !string.IsNullOrWhiteSpace(t.Text))];

    private sealed class Leaving(Action leave) : IDisposable
    {
        public void Dispose() => leave();
    }
}

namespace TaskBoard.Client;

/// <summary>Which forms hold typed input that is not saved, so that leaving can ask first.</summary>
public sealed class UnsavedInput
{
    private readonly HashSet<object> _forms = [];

    public bool Any => _forms.Count > 0;

    public event Action? Changed;

    /// <summary>What was typed has nowhere to go any more, so leaving must not ask about it.</summary>
    public void Clear()
    {
        if (Any)
        {
            _forms.Clear();
            Changed?.Invoke();
        }
    }

    public void Set(object form, bool hasInput)
    {
        var before = Any;
        if (hasInput)
        {
            _forms.Add(form);
        }
        else
        {
            _forms.Remove(form);
        }

        if (Any != before)
        {
            Changed?.Invoke();
        }
    }
}

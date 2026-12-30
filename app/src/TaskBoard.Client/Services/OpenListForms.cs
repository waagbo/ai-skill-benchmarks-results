using TaskBoard.Shared.Api;

namespace TaskBoard.Client.Services;

public enum ListForm
{
    NewCard,
    Rename,
}

/// <summary>
/// Which forms are open in the lists of the board on the screen: the one record of it. A list with an open
/// form stays on the screen when a reload no longer finds it, so that what was typed is not lost with it.
/// </summary>
public sealed class OpenListForms
{
    private readonly Dictionary<Guid, (ListSummary List, int Place, HashSet<ListForm> Forms)> _lists = [];

    public bool IsOpen(Guid listId, ListForm form) =>
        _lists.TryGetValue(listId, out var open) && open.Forms.Contains(form);

    /// <summary>Opens or closes a form of a list. The board is the one on the screen.</summary>
    public void Set(BoardDetails board, ListSummary list, ListForm form, bool isOpen)
    {
        if (isOpen)
        {
            if (!_lists.TryGetValue(list.Id, out var open))
            {
                _lists[list.Id] = open = (list, Array.FindIndex(board.Lists, l => l.Id == list.Id), []);
            }

            open.Forms.Add(form);
        }
        else if (_lists.TryGetValue(list.Id, out var open) && open.Forms.Remove(form) && open.Forms.Count == 0)
        {
            _lists.Remove(list.Id);
        }
    }

    /// <summary>Forgets the forms of a list.</summary>
    public void Close(Guid listId) => _lists.Remove(listId);

    public void Clear() => _lists.Clear();

    /// <summary>The lists to show: those of the board, and the removed ones that still have a form open.</summary>
    public IEnumerable<(ListSummary List, bool Removed)> Shown(BoardDetails board)
    {
        var shown = board.Lists.Select(list => (List: list, Removed: false)).ToList();
        foreach (var (list, place, _) in _lists.Values.OrderBy(open => open.Place))
        {
            if (!board.Lists.Any(l => l.Id == list.Id))
            {
                shown.Insert(Math.Clamp(place, 0, shown.Count), (list, true));
            }
        }

        return shown;
    }
}

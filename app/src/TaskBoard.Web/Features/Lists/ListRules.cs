using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Lists;

public static class ListRules
{
    /// <summary>Archived cards do not count; cards hidden by a filter do.</summary>
    public static bool CanRemove(IEnumerable<Card> cardsInList) => cardsInList.All(c => c.ArchivedAt != null);
}

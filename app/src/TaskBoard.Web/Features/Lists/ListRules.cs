using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Lists;

public static class ListRules
{
    public static bool MayBeRemoved(IEnumerable<Card> cards) => cards.All(c => c.ArchivedAt is not null);
}

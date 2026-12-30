using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Members;

public static class MemberRules
{
    /// <summary>Takes a person off the cards. Each card they were on has changed.</summary>
    public static void Unassign(IEnumerable<Card> cards, Guid userId)
    {
        foreach (var card in cards)
        {
            if (card.Assignees.RemoveAll(a => a.UserId == userId) == 0)
            {
                continue;
            }

            var position = 0;
            foreach (var assignee in card.Assignees.OrderBy(a => a.Position))
            {
                assignee.Position = position++;
            }

            card.Version++;
        }
    }
}

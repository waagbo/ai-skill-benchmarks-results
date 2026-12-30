using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.UnitTests;

public sealed class CardVersionTests
{
    [Theory]
    [InlineData(3, 3, false, false)]
    [InlineData(3, 2, false, true)]
    [InlineData(3, 4, false, true)]
    [InlineData(3, 3, true, true)]
    public void A_change_is_stale_when_the_card_has_changed_or_been_archived_since(
        int current, int startedFrom, bool archived, bool stale)
    {
        var card = new Card
        {
            Title = "card",
            Version = current,
            ArchivedAt = archived ? DateTimeOffset.UtcNow : null,
        };

        Assert.Equal(stale, CardRules.IsStale(card, startedFrom));
    }
}

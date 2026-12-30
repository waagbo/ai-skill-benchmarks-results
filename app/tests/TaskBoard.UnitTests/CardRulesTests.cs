using TaskBoard.Web.Features.Cards;

namespace TaskBoard.UnitTests;

public sealed class CardRulesTests
{
    [Fact]
    public void A_card_unchanged_since_it_was_opened_can_be_saved() =>
        Assert.Null(CardRules.Refusal(archived: false, version: 3, openedVersion: 3));

    [Theory]
    [InlineData(true, 3, CardRules.Archived)]
    [InlineData(false, 4, CardRules.Changed)]
    public void A_card_archived_or_changed_meanwhile_is_not_overwritten(bool archived, int version, string expected) =>
        Assert.Equal(expected, CardRules.Refusal(archived, version, openedVersion: 3));
}

using TaskBoard.Web.Domain;

namespace TaskBoard.UnitTests;

public sealed class CardVersionTests
{
    [Theory]
    [InlineData(3, false, 3, true)]
    [InlineData(4, false, 3, false)]
    [InlineData(3, true, 3, false)] // archived by someone else
    public void A_change_applies_only_to_the_card_the_user_saw(int current, bool archived, int seen, bool allowed) =>
        Assert.Equal(allowed, CardVersions.Allows(current, archived, seen));
}

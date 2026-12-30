using TaskBoard.Rules.Cards;

namespace TaskBoard.UnitTests.Features.Cards;

public class CardVersionTests
{
    [Theory]
    [InlineData(3, 3, false, false)]
    [InlineData(2, 3, false, true)]
    [InlineData(3, 3, true, true)]
    public void A_save_is_stale_after_a_change_or_archiving(int read, int current, bool archived, bool stale) =>
        Assert.Equal(stale, CardVersion.IsStale(read, current, archived));

    [Fact]
    public void Only_a_move_to_another_list_counts_as_a_change()
    {
        var list = Guid.NewGuid();

        Assert.Equal(3, CardVersion.AfterMove(3, list, list));
        Assert.Equal(4, CardVersion.AfterMove(3, list, Guid.NewGuid()));
    }
}

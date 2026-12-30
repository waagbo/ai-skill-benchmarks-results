using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

/// <summary>Where a restored card goes.</summary>
public class RestoringTests
{
    private static readonly Guid First = Guid.NewGuid();
    private static readonly Guid Second = Guid.NewGuid();
    private static readonly Guid Last = Guid.NewGuid();

    [Fact]
    public void A_card_goes_back_to_its_own_list() =>
        Assert.Equal(Second, Restoring.ListFor(Second, [First, Second, Last]));

    [Fact]
    public void When_its_list_was_removed_it_goes_to_the_first_one() =>
        Assert.Equal(First, Restoring.ListFor(Guid.NewGuid(), [First, Second, Last]));

    [Fact]
    public void A_board_with_no_list_has_no_place_for_it() =>
        Assert.Null(Restoring.ListFor(Guid.NewGuid(), []));
}

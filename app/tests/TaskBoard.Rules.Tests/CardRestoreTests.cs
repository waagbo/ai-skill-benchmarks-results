using TaskBoard.Rules;

namespace TaskBoard.Rules.Tests;

public class CardRestoreTests
{
    private static readonly Guid First = Guid.NewGuid();
    private static readonly Guid Former = Guid.NewGuid();
    private static readonly Guid Last = Guid.NewGuid();

    [Fact]
    public void A_restored_card_goes_back_to_its_former_list() =>
        Assert.Equal(Former, CardRestore.TargetList([First, Former, Last], Former));

    [Fact]
    public void It_goes_to_the_first_list_if_the_former_one_has_been_removed() =>
        Assert.Equal(First, CardRestore.TargetList([First, Last], Former));

    [Fact]
    public void With_no_lists_there_is_nowhere_for_it_to_go() =>
        Assert.Null(CardRestore.TargetList([], Former));
}

using TaskBoard.Rules.Archive;

namespace TaskBoard.UnitTests.Features.Archive;

public class RestoreTests
{
    private static readonly Guid Old = Guid.NewGuid(), Chosen = Guid.NewGuid();

    [Fact]
    public void A_card_returns_to_its_old_list_while_that_is_there()
    {
        Assert.Equal(Old, Restore.TargetList(Old, oldListRemoved: false, chosen: null));
        Assert.Equal(Old, Restore.TargetList(Old, oldListRemoved: false, chosen: Chosen));
    }

    [Fact]
    public void A_card_whose_list_is_gone_goes_to_the_chosen_list()
    {
        Assert.Equal(Chosen, Restore.TargetList(Old, oldListRemoved: true, chosen: Chosen));
        Assert.Null(Restore.TargetList(Old, oldListRemoved: true, chosen: null));
    }
}

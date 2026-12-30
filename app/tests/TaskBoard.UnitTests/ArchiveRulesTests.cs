using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.UnitTests;

public sealed class ArchiveRulesTests
{
    private static readonly BoardList First = new() { Name = "First", Position = 0 };
    private static readonly BoardList Second = new() { Name = "Second", Position = 1 };
    private static readonly BoardList Gone = new() { Name = "Gone", RemovedAt = DateTimeOffset.UtcNow };

    [Fact]
    public void A_card_is_restored_to_its_former_list() =>
        Assert.Same(Second, RestoreRules.Target(Second, [First, Second]));

    [Fact]
    public void When_that_list_has_been_removed_it_goes_to_the_first_list() =>
        Assert.Same(First, RestoreRules.Target(Gone, [First, Second]));

    [Fact]
    public void With_no_lists_there_is_nowhere_to_restore_to() =>
        Assert.Null(RestoreRules.Target(Gone, []));

    [Theory]
    [InlineData(true, 4, 4, false)]
    [InlineData(true, 4, 3, true)]
    [InlineData(false, 4, 4, true)]
    public void A_restore_is_stale_when_the_card_has_changed_or_is_no_longer_archived(
        bool archived, int current, int startedFrom, bool stale)
    {
        var card = new Card
        {
            Title = "card",
            Version = current,
            ArchivedAt = archived ? DateTimeOffset.UtcNow : null,
        };

        Assert.Equal(stale, RestoreRules.IsStale(card, startedFrom));
    }
}

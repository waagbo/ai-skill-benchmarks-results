using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Lists;

namespace TaskBoard.UnitTests;

public sealed class ListRulesTests
{
    private static Card Card(bool archived) =>
        new() { Title = "t", ArchivedAt = archived ? DateTimeOffset.UtcNow : null };

    [Fact]
    public void An_empty_list_may_be_removed() => Assert.True(ListRules.MayBeRemoved([]));

    [Fact]
    public void Archived_cards_do_not_count() => Assert.True(ListRules.MayBeRemoved([Card(archived: true)]));

    [Fact]
    public void A_card_on_the_board_keeps_the_list() =>
        Assert.False(ListRules.MayBeRemoved([Card(archived: true), Card(archived: false)]));
}

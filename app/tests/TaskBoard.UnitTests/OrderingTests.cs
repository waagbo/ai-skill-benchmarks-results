using TaskBoard.Web.Data;
using TaskBoard.Web.Features;
using TaskBoard.Web.Features.Lists;

namespace TaskBoard.UnitTests;

public sealed class OrderingTests
{
    [Theory]
    [InlineData("b", -1, "bac")]
    [InlineData("b", 1, "acb")]
    [InlineData("a", -1, "abc")]
    [InlineData("c", 1, "abc")]
    public void An_item_shifts_one_step_and_stays_at_the_edge(string name, int offset, string expected)
    {
        var lists = Lists("abc");

        Ordering.Shift(lists, lists.Single(l => l.Name == name), offset);

        Assert.Equal(expected, Names(lists));
        Assert.Equal([0, 1, 2], lists.Select(l => l.Position));
    }

    [Theory]
    [InlineData("c", "a", "cab")]
    [InlineData("a", "c", "bac")]
    [InlineData("a", null, "bca")]
    [InlineData("b", "b", "abc")]
    public void An_item_is_placed_before_another_or_last(string name, string? before, string expected)
    {
        var lists = Lists("abc");

        Ordering.Place(lists, lists.Single(l => l.Name == name), lists.SingleOrDefault(l => l.Name == before));

        Assert.Equal(expected, Names(lists));
        Assert.Equal([0, 1, 2], lists.Select(l => l.Position));
    }

    [Fact]
    public void An_item_new_to_the_sequence_can_be_placed_in_it()
    {
        var lists = Lists("ab");

        Ordering.Place(lists, new BoardList { Name = "x" }, lists[1]);

        Assert.Equal("axb", Names(lists));
        Assert.Equal([0, 1, 2], lists.Select(l => l.Position));
    }

    [Fact]
    public void A_list_can_be_removed_only_when_no_card_is_left_in_it()
    {
        var list = new BoardList { Name = "a" };
        Assert.True(ListRules.CanRemove(list.Cards));

        list.Cards.Add(new Card { Title = "gone", ArchivedAt = DateTimeOffset.UtcNow });
        Assert.True(ListRules.CanRemove(list.Cards));

        list.Cards.Add(new Card { Title = "here" });
        Assert.False(ListRules.CanRemove(list.Cards));
    }

    private static List<BoardList> Lists(string names) =>
        [.. names.Select((n, i) => new BoardList { Name = n.ToString(), Position = i })];

    private static string Names(IEnumerable<BoardList> lists) => string.Concat(lists.Select(l => l.Name));
}

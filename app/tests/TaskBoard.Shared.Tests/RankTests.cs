using TaskBoard.Shared.Ordering;

namespace TaskBoard.Shared.Tests;

/// <summary>Ranks order Lists and Cards. They are compared ordinally, as the database does with collation "C".</summary>
public class RankTests
{
    private static void AssertOrdered(params string?[] ranks)
    {
        for (var i = 1; i < ranks.Length; i++)
            Assert.True(string.CompareOrdinal(ranks[i - 1], ranks[i]) < 0, $"{ranks[i - 1]} is not before {ranks[i]}");
    }

    [Fact]
    public void A_rank_can_be_made_at_either_end_and_in_between()
    {
        var first = Rank.Between(null, null);
        var before = Rank.Between(null, first);
        var after = Rank.Between(first, null);
        var between = Rank.Between(first, after);

        AssertOrdered(before, first, between, after);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void There_is_always_room_next_to_the_same_neighbour(bool nearLower)
    {
        var (lower, upper) = (Rank.Between(null, null), Rank.Between(Rank.Between(null, null), null));

        for (var i = 0; i < 500; i++)
        {
            var middle = Rank.Between(lower, upper);
            AssertOrdered(lower, middle, upper);
            (lower, upper) = nearLower ? (lower, middle) : (middle, upper);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Ranks_stay_short_when_items_are_added_at_one_end(bool atEnd)
    {
        var rank = Rank.Between(null, null);

        for (var i = 0; i < 500; i++)
        {
            var next = atEnd ? Rank.Between(rank, null) : Rank.Between(null, rank);
            if (atEnd) AssertOrdered(rank, next);
            else AssertOrdered(next, rank);
            rank = next;
        }

        Assert.InRange(rank.Length, 1, 30);
    }

    [Theory]
    [InlineData("i", "i")]
    [InlineData("r", "i")]
    public void Neighbours_that_are_not_in_order_are_refused(string before, string after) =>
        Assert.Throws<ArgumentException>(() => Rank.Between(before, after));
}

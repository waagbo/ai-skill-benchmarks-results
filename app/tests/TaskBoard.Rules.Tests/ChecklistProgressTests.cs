using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class ChecklistProgressTests
{
    [Fact]
    public void Progress_is_the_number_of_ticked_items_out_of_all_of_them()
    {
        var progress = ChecklistProgress.Of([true, true, false, true, false]);

        Assert.Equal((3, 5), (progress.Done, progress.Total));
        Assert.Equal("3 of 5", progress.ToString());
        Assert.False(progress.Complete);
    }

    [Fact]
    public void A_Checklist_with_every_item_ticked_is_complete() =>
        Assert.True(ChecklistProgress.Of([true, true, true, true]).Complete);

    [Theory]
    [InlineData(new bool[0], "0 of 0")]
    [InlineData(new[] { false, false, false, false }, "0 of 4")]
    public void A_Checklist_with_nothing_ticked_or_no_items_is_not_complete(bool[] ticked, string shown)
    {
        var progress = ChecklistProgress.Of(ticked);

        Assert.Equal(shown, progress.ToString());
        Assert.False(progress.Complete);
    }
}

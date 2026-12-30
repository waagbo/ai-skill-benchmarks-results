namespace TaskBoard.Rules.Tests;

public class ChecklistProgressTests
{
    [Fact]
    public void Progress_counts_the_ticked_items()
    {
        var progress = ChecklistProgress.Of([true, false, true, true, false]);

        Assert.Equal(new ChecklistProgress(Done: 3, Total: 5), progress);
        Assert.Equal("3 of 5", progress.Text);
        Assert.True(progress.HasItems);
        Assert.False(progress.IsComplete);
    }

    [Fact]
    public void A_checklist_is_complete_when_every_item_is_ticked() =>
        Assert.True(new ChecklistProgress(4, 4).IsComplete);

    [Fact]
    public void A_checklist_with_nothing_ticked_is_shown_and_not_complete()
    {
        var progress = new ChecklistProgress(0, 4);

        Assert.True(progress.HasItems);
        Assert.False(progress.IsComplete);
        Assert.Equal("0 of 4", progress.Text);
    }

    [Fact]
    public void Without_items_there_is_nothing_to_show()
    {
        var progress = ChecklistProgress.Of([]);

        Assert.False(progress.HasItems);
        Assert.False(progress.IsComplete);
    }
}

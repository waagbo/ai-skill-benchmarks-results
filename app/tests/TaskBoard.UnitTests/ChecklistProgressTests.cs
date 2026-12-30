using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class ChecklistProgressTests
{
    [Fact]
    public void Counts_the_ticked_items()
    {
        var progress = ChecklistProgress.Of([true, false, true]);

        Assert.Equal((2, 3, false, "2 of 3", 67), (progress.Done, progress.Total, progress.Complete, progress.Text, progress.Percent));
    }

    [Fact]
    public void Is_complete_when_every_item_is_ticked() => Assert.True(ChecklistProgress.Of([true, true]).Complete);

    [Fact]
    public void An_empty_checklist_is_not_complete()
    {
        var progress = ChecklistProgress.Of([]);

        Assert.False(progress.Complete);
        Assert.Equal(0, progress.Percent);
    }
}

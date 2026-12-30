using TaskBoard.Domain;

namespace TaskBoard.Domain.Tests;

public sealed class ChecklistProgressTests
{
    [Fact]
    public void Progress_counts_the_ticked_items_among_all_items()
    {
        var progress = ChecklistProgress.Of([true, false, true, false, true]);

        Assert.Equal((3, 5), (progress.Done, progress.Total));
        Assert.False(progress.IsComplete);
    }

    [Fact]
    public void A_checklist_with_every_item_ticked_is_complete() =>
        Assert.True(ChecklistProgress.Of([true, true]).IsComplete);

    [Fact]
    public void An_empty_checklist_is_not_complete()
    {
        var progress = ChecklistProgress.Of([]);

        Assert.Equal((0, 0), (progress.Done, progress.Total));
        Assert.False(progress.IsComplete);
    }
}

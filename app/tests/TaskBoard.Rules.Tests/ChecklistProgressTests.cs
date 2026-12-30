namespace TaskBoard.Rules.Tests;

public class ChecklistProgressTests
{
    [Fact]
    public void Progress_is_the_number_ticked_out_of_the_total()
    {
        var progress = ChecklistProgress.Of([true, false, true, true, false]);

        Assert.Equal((3, 5), (progress.Ticked, progress.Total));
        Assert.Equal("3 of 5", progress.ToString());
        Assert.True(progress.HasItems);
        Assert.False(progress.IsComplete);
    }

    [Fact]
    public void A_Checklist_is_complete_when_all_its_items_are_ticked()
    {
        Assert.True(ChecklistProgress.Of([true, true]).IsComplete);
        Assert.False(ChecklistProgress.Of([false]).IsComplete);
    }

    [Fact]
    public void A_Checklist_without_items_has_no_progress_and_is_not_complete()
    {
        var progress = ChecklistProgress.Of([]);

        Assert.False(progress.HasItems);
        Assert.False(progress.IsComplete);
    }
}

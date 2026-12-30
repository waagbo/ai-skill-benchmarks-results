using TaskBoard.Shared.Cards;

namespace TaskBoard.Shared.Tests;

public class ChecklistProgressTests
{
    [Fact]
    public void A_Card_without_items_has_no_progress() => Assert.Null(ChecklistProgress.Of([]));

    [Theory]
    [InlineData(new[] { false, false }, "0 of 2", false)]
    [InlineData(new[] { true, false, true }, "2 of 3", false)]
    [InlineData(new[] { true, true }, "2 of 2", true)]
    public void Progress_counts_the_ticked_items_and_is_complete_when_all_are(bool[] ticks, string shown, bool complete)
    {
        var progress = ChecklistProgress.Of(ticks)!;

        Assert.Equal((shown, complete), (progress.ToString(), progress.IsComplete));
    }
}

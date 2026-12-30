using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

public class ChecklistProgressTests
{
    [Theory]
    [InlineData(new[] { false, false, false, false }, "0 of 4", false)]
    [InlineData(new[] { true, false, true }, "2 of 3", false)]
    [InlineData(new[] { true, true, true }, "3 of 3", true)]
    [InlineData(new[] { true }, "1 of 1", true)]
    public void Progress_counts_the_ticked_items_and_says_when_all_are(bool[] ticked, string says, bool finished)
    {
        var progress = ChecklistProgress.Of(ticked)!;

        Assert.Equal(says, progress.ToString());
        Assert.Equal(finished, progress.IsFinished);
    }

    [Fact]
    public void A_card_without_items_has_no_progress() => Assert.Null(ChecklistProgress.Of([]));
}

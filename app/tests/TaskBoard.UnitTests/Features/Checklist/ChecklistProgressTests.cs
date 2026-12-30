using TaskBoard.Rules.Checklist;

namespace TaskBoard.UnitTests.Features.Checklist;

public class ChecklistProgressTests
{
    [Theory]
    [InlineData(0, 4, "0 of 4", false)]
    [InlineData(3, 5, "3 of 5", false)]
    [InlineData(4, 4, "4 of 4", true)]
    [InlineData(0, 0, "0 of 0", false)]
    public void A_checklist_is_complete_when_it_has_items_and_all_are_ticked(int done, int total, string text, bool complete)
    {
        var progress = new ChecklistProgress(done, total);

        Assert.Equal((text, complete), (progress.ToString(), progress.IsComplete));
    }
}

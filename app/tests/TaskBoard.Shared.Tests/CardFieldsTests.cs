using TaskBoard.Shared.Cards;

namespace TaskBoard.Shared.Tests;

public class CardFieldsTests
{
    [Fact]
    public void Assignees_who_are_no_longer_Members_are_dropped()
    {
        Guid alice = Guid.NewGuid(), bob = Guid.NewGuid(), carol = Guid.NewGuid();
        var fields = new CardFields { AssigneeIds = [alice, carol] };

        fields.KeepAssignees([alice, bob]);

        Assert.Equal([alice], fields.AssigneeIds);
    }
}

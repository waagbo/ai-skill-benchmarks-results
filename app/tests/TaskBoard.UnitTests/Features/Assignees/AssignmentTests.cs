using TaskBoard.Rules.Assignees;

namespace TaskBoard.UnitTests.Features.Assignees;

public class AssignmentTests
{
    private static readonly Guid Alice = Guid.NewGuid();
    private static readonly Guid Bob = Guid.NewGuid();
    private static readonly Guid Carol = Guid.NewGuid();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Only_members_can_be_assigned(bool isMember)
    {
        Guid[] members = isMember ? [Alice, Carol] : [Alice];

        Assert.Equal(isMember, Assignment.IsAllowed([Alice, Carol], members));
    }

    [Fact]
    public void A_change_names_only_who_differs()
    {
        var change = Assignment.Change(current: [Alice, Bob], requested: [Bob, Carol, Carol]);

        Assert.Equal([Carol], change.Added);
        Assert.Equal([Alice], change.Removed);
    }
}

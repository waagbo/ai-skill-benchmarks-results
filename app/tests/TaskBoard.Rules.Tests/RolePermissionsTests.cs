namespace TaskBoard.Rules.Tests;

public class RolePermissionsTests
{
    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Member, false)]
    public void Only_the_Owner_manages_Members(BoardRole role, bool may) =>
        Assert.Equal(may, role.MayManageMembers());

    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Member, false)]
    public void Only_the_Owner_deletes_the_Board(BoardRole role, bool may) =>
        Assert.Equal(may, role.MayDeleteBoard());

    [Theory]
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Member, true)]
    public void Anyone_but_the_Owner_can_be_removed(BoardRole role, bool may) =>
        Assert.Equal(may, role.MayBeRemoved());
}

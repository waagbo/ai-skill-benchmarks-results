using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

/// <summary>What a role may do on a board.</summary>
public class BoardRoleTests
{
    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Member, false)]
    public void Only_the_Owner_adds_and_removes_members(BoardRole role, bool may) =>
        Assert.Equal(may, role.MayManageMembers());

    [Theory]
    [InlineData(BoardRole.Owner, false)]
    [InlineData(BoardRole.Member, true)]
    public void The_Owner_cannot_be_removed(BoardRole role, bool may) =>
        Assert.Equal(may, role.MayBeRemoved());

    [Theory]
    [InlineData(BoardRole.Owner, true)]
    [InlineData(BoardRole.Member, false)]
    public void Only_the_Owner_deletes_the_board(BoardRole role, bool may) =>
        Assert.Equal(may, role.MayDeleteBoard());
}

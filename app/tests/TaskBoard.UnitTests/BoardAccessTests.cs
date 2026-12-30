using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.UnitTests;

public sealed class BoardAccessTests
{
    // The table under "Roles and access" in the spec.
    [Theory]
    [InlineData(BoardRole.Owner, BoardAction.Contribute, true)]
    [InlineData(BoardRole.Owner, BoardAction.ManageMembers, true)]
    [InlineData(BoardRole.Owner, BoardAction.DeleteBoard, true)]
    [InlineData(BoardRole.Member, BoardAction.Contribute, true)]
    [InlineData(BoardRole.Member, BoardAction.ManageMembers, false)]
    [InlineData(BoardRole.Member, BoardAction.DeleteBoard, false)]
    [InlineData(null, BoardAction.Contribute, false)]
    [InlineData(null, BoardAction.ManageMembers, false)]
    [InlineData(null, BoardAction.DeleteBoard, false)]
    public void A_role_allows_exactly_what_the_access_table_says(BoardRole? role, BoardAction action, bool allowed) =>
        Assert.Equal(allowed, BoardAccess.Allows(role, action));

    [Fact]
    public void Only_members_see_a_board_and_nobody_sees_a_deleted_one()
    {
        var alice = Guid.NewGuid();
        var carol = Guid.NewGuid();
        var live = Board("live", alice);
        var deleted = Board("deleted", alice);
        deleted.DeletedAt = DateTimeOffset.UtcNow;
        var boards = new[] { live, deleted }.AsQueryable();

        Assert.Equal([live], boards.VisibleTo(alice));
        Assert.Empty(boards.VisibleTo(carol));
    }

    private static Board Board(string name, Guid ownerId)
    {
        var board = new Board { Name = name };
        board.Members.Add(new BoardMember { UserId = ownerId, Role = BoardRole.Owner });
        return board;
    }
}

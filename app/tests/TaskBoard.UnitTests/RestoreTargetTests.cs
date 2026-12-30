using TaskBoard.Web.Domain;

namespace TaskBoard.UnitTests;

public sealed class RestoreTargetTests
{
    private static readonly Guid First = Guid.NewGuid(), Former = Guid.NewGuid();

    [Fact]
    public void The_former_list_if_it_is_still_there() => Assert.Equal(Former, RestoreTarget.Choose(Former, [First, Former]));

    [Fact]
    public void Otherwise_the_first_list() => Assert.Equal(First, RestoreTarget.Choose(Former, [First]));

    [Fact]
    public void None_when_the_board_has_no_lists() => Assert.Null(RestoreTarget.Choose(Former, []));
}

using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class ListRemovalTests
{
    [Fact]
    public void A_List_without_Cards_other_than_Archived_cards_can_be_removed() =>
        Assert.True(ListRemoval.CanRemove(0));

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void A_List_that_holds_a_Card_that_is_not_archived_cannot_be_removed(int cards) =>
        Assert.False(ListRemoval.CanRemove(cards));

    [Fact]
    public void A_removed_List_has_taken_with_it_a_Card_last_seen_there_and_no_longer_on_the_Board() =>
        Assert.True(ListRemoval.HasTaken(BoardWith(lists: [Guid.NewGuid()]), Guid.NewGuid(), Guid.NewGuid()));

    [Fact]
    public void A_Card_moved_out_of_a_List_before_it_was_removed_has_not_been_taken()
    {
        var card = CardIn(Guid.NewGuid());

        Assert.False(ListRemoval.HasTaken(BoardWith(lists: [card.ListId], card), card.Id, Guid.NewGuid()));
    }

    [Fact]
    public void A_Card_archived_from_a_List_that_is_still_there_has_not_been_taken()
    {
        var list = Guid.NewGuid();

        Assert.False(ListRemoval.HasTaken(BoardWith(lists: [list]), Guid.NewGuid(), list));
    }

    private static CardDto CardIn(Guid listId) => new()
    {
        Id = Guid.NewGuid(),
        ListId = listId,
        Title = "Fix the menu",
        Description = "",
        DueDate = null,
        Checklist = [],
        LabelIds = [],
        AssigneeIds = [],
        CommentCount = 0,
        Version = 1,
    };

    private static BoardDto BoardWith(Guid[] lists, params CardDto[] cards) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Website relaunch",
        Role = BoardRole.Editor,
        Members = [],
        Lists = [.. lists.Select(id => new BoardListDto(id, "Doing"))],
        Cards = cards,
        Labels = [],
    };
}

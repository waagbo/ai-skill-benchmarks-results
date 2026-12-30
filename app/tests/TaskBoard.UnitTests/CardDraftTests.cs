using TaskBoard.Client.Components;
using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public sealed class CardDraftTests
{
    private static CardDto Card(string title) => new(Guid.NewGuid(), title, "", null, 0, [], [], []);

    private static readonly ListDto Todo = new(Guid.NewGuid(), "Todo", [Card("a"), Card("b")]);
    private static readonly ListDto Done = new(Guid.NewGuid(), "Done", [Card("c"), Card("d")]);

    private static CardDraft Draft() => new(Todo.Cards[1], Todo);

    [Fact]
    public void Choosing_only_another_list_asks_for_its_bottom()
    {
        var draft = Draft();

        draft.ChooseList(Done);

        // No number: the list may have grown since this copy of the board was read.
        Assert.Null(draft.ToRequest().Position);
        Assert.Equal(3, draft.Position);
    }

    [Fact]
    public void A_chosen_position_is_sent()
    {
        var draft = Draft();
        draft.ChooseList(Done);

        draft.Position = 1;

        Assert.Equal(1, draft.ToRequest().Position);
    }

    [Fact]
    public void Going_back_to_where_the_card_was_is_no_move()
    {
        var draft = Draft();

        draft.Position = 1;
        draft.Position = 2;

        Assert.Null(draft.ToRequest().Position);
    }
}

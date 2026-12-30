using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.UnitTests;

public sealed class ChecklistRulesTests
{
    [Fact]
    public void Items_are_added_ticked_renamed_and_removed_to_match_what_was_saved()
    {
        var card = CardWith("one", "two", "three");
        var (one, two) = (card.Checklist[0], card.Checklist[1]);

        var error = ChecklistRules.Apply(card,
        [
            new ChecklistItemInput(one.Id, "one", true),
            new ChecklistItemInput(two.Id, "  second  ", false),
            new ChecklistItemInput(null, "four", false),
        ]);

        Assert.Null(error);
        Assert.Equal(["one:True:0", "second:False:1", "four:False:2"], Describe(card));
        // Items that stay are the same items, not copies.
        Assert.Same(one, card.Checklist.Single(i => i.Id == one.Id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void An_item_must_have_text_and_nothing_changes_when_one_does_not(string? text)
    {
        var card = CardWith("one");

        var error = ChecklistRules.Apply(card, [new ChecklistItemInput(null, text!, false)]);

        Assert.NotNull(error);
        Assert.Equal(["one:False:0"], Describe(card));
    }

    [Fact]
    public void A_missing_item_is_refused() =>
        Assert.NotNull(ChecklistRules.Apply(CardWith("one"), [null!]));

    [Fact]
    public void An_item_has_at_most_200_characters()
    {
        Assert.Null(ChecklistRules.Apply(CardWith(), [new ChecklistItemInput(null, new string('a', 200), false)]));
        Assert.NotNull(ChecklistRules.Apply(CardWith(), [new ChecklistItemInput(null, new string('a', 201), false)]));
    }

    [Fact]
    public void A_checklist_has_at_most_200_items_and_nothing_changes_when_there_are_more()
    {
        var card = CardWith("one");

        var error = ChecklistRules.Apply(card, NewItems(201));

        Assert.NotNull(error);
        Assert.Equal(["one:False:0"], Describe(card));
        Assert.Null(ChecklistRules.Apply(card, NewItems(200)));
    }

    [Fact]
    public void An_id_that_is_not_on_the_card_or_is_listed_twice_is_refused()
    {
        var card = CardWith("one");
        var id = card.Checklist[0].Id;

        Assert.NotNull(ChecklistRules.Apply(card, [new ChecklistItemInput(Guid.NewGuid(), "stranger", false)]));
        Assert.NotNull(ChecklistRules.Apply(card,
            [new ChecklistItemInput(id, "a", false), new ChecklistItemInput(id, "b", false)]));
        Assert.Equal(["one:False:0"], Describe(card));
    }

    private static List<ChecklistItemInput> NewItems(int count) =>
        [.. Enumerable.Range(0, count).Select(i => new ChecklistItemInput(null, $"item {i}", false))];

    private static Card CardWith(params string[] items)
    {
        var card = new Card { Title = "card" };
        card.Checklist.AddRange(items.Select((text, i) => new ChecklistItem { Text = text, Position = i }));
        return card;
    }

    private static IEnumerable<string> Describe(Card card) =>
        card.Checklist.OrderBy(i => i.Position).Select(i => $"{i.Text}:{i.Done}:{i.Position}");
}

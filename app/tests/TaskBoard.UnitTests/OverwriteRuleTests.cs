using TaskBoard.Web.Rules;
using Xunit;

namespace TaskBoard.UnitTests;

/// <summary>Nobody overwrites what someone else did in the meantime, and nothing is deleted.</summary>
public sealed class OverwriteRuleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void An_edit_of_a_card_that_has_changed_is_refused()
    {
        var card = Make.Card();
        var stale = Make.Unchanged(card) with { Title = "Mine" };
        card.Version++;

        var error = CardRules.Edit(card, stale, Make.Board(card));

        Assert.Equal(RuleError.Conflict(CardRules.ChangedByOthers), error);
        Assert.Equal("A card", card.Title);
    }

    [Fact]
    public void An_edit_of_a_card_that_has_been_archived_is_refused()
    {
        var card = Make.Card();
        var request = Make.Unchanged(card);
        card.ArchivedAt = Now;

        Assert.Equal(RuleError.Conflict(CardRules.ArchivedByOthers), CardRules.Edit(card, request, Make.Board(card)));
    }

    [Fact]
    public void Choosing_a_list_does_not_undo_a_move_made_in_the_meantime()
    {
        var card = Make.Card();
        var (chosen, elsewhere) = (Guid.NewGuid(), Guid.NewGuid());
        var request = Make.Unchanged(card) with { MoveToListId = chosen };
        Ordering.PlaceCard(card, [], elsewhere, beforeCardId: null);

        var error = CardRules.Edit(card, request, Make.Board(card, lists: [chosen]));

        Assert.Equal(RuleError.Conflict(CardRules.MovedByOthers), error);
    }

    [Fact]
    public void Editing_the_content_of_a_card_that_has_been_moved_is_fine()
    {
        var card = Make.Card();
        var request = Make.Unchanged(card) with { Title = "Mine" };
        Ordering.PlaceCard(card, [], Guid.NewGuid(), beforeCardId: null);

        Assert.Null(CardRules.Edit(card, request, Make.Board(card)));
        Assert.Equal("Mine", card.Title);
    }

    [Fact]
    public void A_card_can_only_be_moved_from_where_the_user_saw_it()
    {
        var card = Make.Card();
        var seen = card.MoveCount;

        Assert.Null(CardRules.NotMoved(card, seen));

        // Someone else moves it within the same list, which counts too.
        var other = Make.Card("other", card.ListId);
        Ordering.PlaceCard(card, [other], card.ListId, other.Id);
        Assert.Equal(RuleError.Conflict(CardRules.MovedByOthers), CardRules.NotMoved(card, seen));

        card.ArchivedAt = Now;
        Assert.Equal(RuleError.Conflict(CardRules.ArchivedByOthers), CardRules.NotMoved(card, card.MoveCount));
    }

    [Fact]
    public void Removing_a_card_archives_it()
    {
        var card = Make.Card();
        Make.Item(card, "kept");

        Assert.Null(CardRules.Archive(card, card.Version, card.MoveCount, Now));

        Assert.Equal(Now, card.ArchivedAt);
        Assert.Equal(8, card.Version);
        Assert.Single(card.Checklist);
    }

    [Fact]
    public void A_card_that_has_changed_is_not_archived_unseen()
    {
        var card = Make.Card();

        Assert.Equal(RuleFailure.Conflict, CardRules.Archive(card, card.Version - 1, card.MoveCount, Now)?.Failure);
        Assert.Null(card.ArchivedAt);
    }

    [Fact]
    public void A_card_that_has_been_moved_is_not_archived_unseen()
    {
        var card = Make.Card();

        Assert.Equal(RuleError.Conflict(CardRules.MovedByOthers), CardRules.Archive(card, card.Version, card.MoveCount - 1, Now));
        Assert.Null(card.ArchivedAt);
    }

    [Fact]
    public void Archiving_an_archived_card_does_nothing()
    {
        var card = Make.Card();
        card.ArchivedAt = Now;

        Assert.Null(CardRules.Archive(card, version: 0, moveCount: 0, Now.AddDays(1)));
        Assert.Equal(Now, card.ArchivedAt);
    }

    [Fact]
    public void A_restored_card_goes_to_the_end_of_its_list()
    {
        var card = Make.Card(position: 1);
        var listId = card.ListId;
        card.ArchivedAt = Now;

        Assert.Null(CardRules.Restore(card, positionAtEnd: 5));

        Assert.Null(card.ArchivedAt);
        Assert.Equal((listId, 5, 8), (card.ListId, card.Position, card.Version));
        Assert.Equal(RuleFailure.Conflict, CardRules.Restore(card, 6)?.Failure);
    }

    [Fact]
    public void Losing_an_assignee_makes_a_card_count_as_changed()
    {
        var card = Make.Card();
        var person = Guid.NewGuid();
        card.Assignees.Add(new() { CardId = card.Id, UserId = person });

        CardRules.Unassign(card, Guid.NewGuid());
        Assert.Equal(7, card.Version);

        CardRules.Unassign(card, person);
        Assert.Empty(card.Assignees);
        Assert.Equal(8, card.Version);
    }
}

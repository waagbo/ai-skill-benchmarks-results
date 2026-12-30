using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.UnitTests;

public sealed class ArchiveTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Archiving_keeps_the_card_and_marks_it_changed()
    {
        var card = new Card { Title = "c", Description = "d", Version = 2 };

        CardEdits.Archive(card, Now);

        Assert.Equal((Now, 3, "d"), (card.ArchivedAt, card.Version, card.Description));
    }

    [Fact]
    public void A_restored_card_goes_to_the_bottom_of_its_list()
    {
        var list = new CardList { Name = "l", Position = 1 };
        var card = new Card { Title = "c", ArchivedAt = Now, Position = 0 };

        CardEdits.Restore(card, list, lastCardPosition: 4, lastListPosition: 7);

        Assert.Equal(((DateTimeOffset?)null, 5, 1), (card.ArchivedAt, card.Position, list.Position));
    }

    [Fact]
    public void Restoring_into_a_removed_list_brings_the_list_back_last()
    {
        var list = new CardList { Name = "l", Position = 1, RemovedAt = Now };
        var card = new Card { Title = "c", ArchivedAt = Now };

        CardEdits.Restore(card, list, lastCardPosition: null, lastListPosition: 7);

        Assert.Equal(((DateTimeOffset?)null, 8, 0), (list.RemovedAt, list.Position, card.Position));
    }
}

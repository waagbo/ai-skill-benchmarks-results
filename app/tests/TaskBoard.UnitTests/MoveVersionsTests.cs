using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class MoveVersionsTests
{
    private static readonly Guid Card = Guid.NewGuid();

    [Fact]
    public void A_move_goes_out_with_the_version_the_person_was_looking_at_when_they_made_it() =>
        Assert.Equal(4, new MoveVersions().ToSend(Card, seen: 4));

    [Fact]
    public void A_move_queued_behind_ones_own_earlier_move_uses_the_version_that_move_produced()
    {
        var versions = new MoveVersions();
        versions.Moved(Card, 5);

        Assert.Equal(5, versions.ToSend(Card, seen: 4));
    }

    [Fact]
    public void Having_since_looked_at_a_newer_card_counts_for_more_than_an_old_move()
    {
        var versions = new MoveVersions();
        versions.Moved(Card, 5);

        Assert.Equal(7, versions.ToSend(Card, seen: 7));
        Assert.Equal(2, versions.ToSend(Guid.NewGuid(), seen: 2));
    }
}
